namespace MediStock;

public partial class Form1 : Form
{
    private readonly StockDatabase database;
    private readonly AccountStore accounts;
    private readonly StockTheme theme;
    private readonly TextBox username;
    private readonly TextBox password;
    private readonly Label message;
    private readonly Button themeButton;
    private readonly Label title;
    private readonly Label description;
    private readonly Control credentials;
    private readonly Button submit;
    private readonly Button recover;
    private bool accountStateLoaded;
    private bool needsSetup;

    public Form1() : this(new StockDatabase(), new StockTheme())
    {
    }

    internal Form1(StockDatabase database, StockTheme theme)
    {
        InitializeComponent();
        this.database = database;
        accounts = new AccountStore(database);
        this.theme = theme;
        StockUi.ConfigureWindow(this, "Giriş");

        username = StockUi.Input("Kullanıcı adı", "Kullanıcı adını gir");
        password = StockUi.Input("Şifre", "Şifreni gir", password: true);
        username.MaxLength = AccountCredentials.MaximumUsernameLength;
        password.MaxLength = AccountCredentials.PasswordInputLimit;
        message = StockUi.Muted("");
        message.Tag = StockStyle.Danger;
        message.Visible = false;
        themeButton = StockUi.Button("", ToggleTheme);

        submit = StockUi.Button("Giriş Yap   ›", Submit, StockStyle.Primary);
        submit.AccessibleName = "Giriş Yap";
        submit.Height = 42;
        AcceptButton = submit;
        recover = StockUi.Button("Şifremi Unuttum", () => OpenAccountDialog(recovering: true), StockStyle.Ghost);
        recover.Margin = new Padding(0, 7, 0, 0);
        recover.Visible = false;

        title = StockUi.Title("Oturum aç");
        description = StockUi.Muted("MediStock hesabınla devam et.", 23);
        credentials = StockUi.Stack(
            StockUi.Text("Kullanıcı adı"), StockUi.Field(username),
            StockUi.Text("Şifre"), StockUi.Field(password));
        var fields = StockUi.Stack(title, description, credentials, submit, recover, message);
        fields.Dock = DockStyle.None;
        fields.Anchor = AnchorStyles.None;
        fields.MinimumSize = new Size(340, 0);
        message.Margin = new Padding(0, 8, 0, 0);

        var signInArea = StockUi.Layout(1, 1, new Padding(22));
        signInArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        signInArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        signInArea.Controls.Add(fields, 0, 0);

        var body = StockUi.Layout(2, 1);
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(new LoginArtwork(), 0, 0);
        body.Controls.Add(signInArea, 1, 0);

        var layout = StockUi.Layout(1, 2);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(StockUi.TopBar(themeButton), 0, 0);
        layout.Controls.Add(body, 0, 1);
        Controls.Add(layout);

        Shown += (_, _) =>
        {
            if (RefreshAccountMode() && needsSetup)
                submit.Focus();
            else
                username.Focus();
        };
        HandleCreated += (_, _) => StockUi.ApplyCaption(this, theme);
        StockUi.ApplyWindowTheme(this, theme, themeButton);
    }

    private void Submit()
    {
        if (!accountStateLoaded && !RefreshAccountMode())
            return;
        if (needsSetup)
            OpenAccountDialog(recovering: false);
        else
            SignIn();
    }

    private bool RefreshAccountMode()
    {
        accountStateLoaded = StockUi.TryData(this, () => needsSetup = !accounts.HasAccount());
        if (!accountStateLoaded)
            return false;

        title.Text = needsSetup ? "İlk kurulum" : "Oturum aç";
        description.Text = needsSetup ? "Bu cihazda kullanacağın yönetici hesabını oluştur." : "MediStock hesabınla devam et.";
        credentials.Visible = !needsSetup;
        recover.Visible = !needsSetup;
        submit.AccessibleName = needsSetup ? "Yönetici Hesabı Oluştur" : "Giriş Yap";
        submit.Text = submit.AccessibleName + "   ›";
        return true;
    }

    private void OpenAccountDialog(bool recovering)
    {
        message.Visible = false;
        password.Clear();
        using var dialog = new AccountDialog(accounts, theme, recovering, username.Text);
        dialog.ShowDialog(this);
        if (!RefreshAccountMode() || needsSetup)
            return;
        if (dialog.SavedUsername is { } name)
        {
            username.Text = name;
            StockUi.ShowStatus(message, theme,
                recovering ? "Şifren yenilendi. Yeni şifrenle giriş yap." : "Hesabın hazır. Şifrenle giriş yap.");
        }
        password.Focus();
    }

    private void SignIn()
    {
        if (string.IsNullOrWhiteSpace(username.Text) || password.TextLength == 0)
        {
            StockUi.ShowStatus(message, theme, "Kullanıcı adı ve şifre gir.", error: true);
            (string.IsNullOrWhiteSpace(username.Text) ? username : password).Focus();
            return;
        }

        bool verified = false;
        if (!StockUi.TryData(this, () => verified = accounts.VerifyLogin(username.Text, password.Text)))
            return;
        password.Clear();
        if (!verified)
        {
            StockUi.ShowStatus(message, theme, "Giriş bilgileri geçersiz. Birden fazla denediysen bir dakika bekle.", error: true);
            password.Focus();
            return;
        }

        message.Visible = false;
        using var dashboard = new Form2(database, theme)
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds,
            WindowState = WindowState
        };

        Hide();
        var result = dashboard.ShowDialog();
        if (result != DialogResult.OK)
        {
            Close();
            return;
        }

        WindowState = FormWindowState.Normal;
        Bounds = dashboard.WindowState == FormWindowState.Normal ? dashboard.Bounds : dashboard.RestoreBounds;
        WindowState = dashboard.WindowState;
        StockUi.ApplyWindowTheme(this, theme, themeButton);
        Show();
        username.Focus();
    }

    private void ToggleTheme()
    {
        theme.IsDark = !theme.IsDark;
        StockUi.ApplyWindowTheme(this, theme, themeButton);
    }
}
