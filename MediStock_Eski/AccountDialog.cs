namespace MediStock;

internal sealed class AccountDialog : Form
{
    private readonly StockTheme theme;
    private readonly AccountStore accounts;
    private readonly bool recovering;
    private readonly Panel content = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly TextBox username;
    private readonly TextBox? recoveryCode;
    private readonly TextBox password;
    private readonly TextBox confirmation;
    private readonly Label error = StockUi.Muted("");

    internal string? SavedUsername { get; private set; }

    internal AccountDialog(AccountStore accounts, StockTheme theme, bool recovering, string initialUsername)
    {
        this.theme = theme;
        this.accounts = accounts;
        this.recovering = recovering;

        string title = recovering ? "Şifreyi sıfırla" : "Yönetici hesabı oluştur";
        Text = "MediStock - " + title;
        ClientSize = new Size(460, recovering ? 510 : 430);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        Font = StockUi.BodyFont;

        username = StockUi.Input("Kullanıcı adı", "Kullanıcı adını gir");
        username.MaxLength = AccountCredentials.MaximumUsernameLength;
        username.Text = initialUsername;
        password = StockUi.Input("Yeni şifre",
            $"{AccountCredentials.MinimumPasswordLength}–{AccountCredentials.MaximumPasswordLength} karakter", password: true);
        confirmation = StockUi.Input("Şifre tekrarı", "Yeni şifreyi tekrar gir", password: true);
        password.MaxLength = confirmation.MaxLength = AccountCredentials.PasswordInputLimit;
        var passwordLabel = StockUi.Text("Yeni şifre");
        password.TextChanged += (_, _) =>
        {
            int? length = AccountCredentials.PasswordLength(password.Text);
            passwordLabel.Text = length is > 0 ? $"Yeni şifre ({length} karakter)" : "Yeni şifre";
        };

        var controls = new List<Control>
        {
            StockUi.Heading(title),
            StockUi.Muted(recovering ? "Kaydettiğin kurtarma kodunu kullan."
                : "İlk giriş için bu cihazda bir yönetici hesabı oluştur.", 17),
            StockUi.Text("Kullanıcı adı"),
            StockUi.Field(username)
        };
        if (recovering)
        {
            recoveryCode = StockUi.Input("Kurtarma kodu", "Kaydettiğin tek kullanımlık kod");
            recoveryCode.MaxLength = 100;
            controls.Add(StockUi.Text("Kurtarma kodu"));
            controls.Add(StockUi.Field(recoveryCode));
        }
        controls.AddRange([
            passwordLabel, StockUi.Field(password),
            StockUi.Text("Şifre tekrarı"), StockUi.Field(confirmation)
        ]);

        var save = StockUi.Button(recovering ? "Şifreyi Yenile" : "Hesabı Oluştur", Save, StockStyle.Primary);
        var cancel = StockUi.Button("Vazgeç", () => DialogResult = DialogResult.Cancel);
        cancel.DialogResult = DialogResult.Cancel;
        save.Width = 145;
        cancel.Width = 96;
        cancel.Margin = new Padding(0, 0, 8, 0);
        var actions = new FlowLayoutPanel
        {
            Height = 40,
            Margin = Padding.Empty,
            FlowDirection = FlowDirection.RightToLeft
        };
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        error.Tag = StockStyle.Danger;
        error.Margin = new Padding(0, 0, 0, 9);
        error.MaximumSize = new Size(405, 0);
        error.Visible = false;
        controls.AddRange([error, actions]);
        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(content);
        ShowPage(controls.ToArray());
        Shown += (_, _) => (recovering && username.TextLength != 0 ? recoveryCode! : username).Focus();
        HandleCreated += (_, _) => StockUi.ApplyCaption(this, theme);
    }

    private void Save()
    {
        string name = username.Text.Trim();
        if (!AccountCredentials.IsValidUsername(name))
        {
            ShowError("Geçerli bir kullanıcı adı gir.", username);
            return;
        }
        if (recovering && string.IsNullOrWhiteSpace(recoveryCode!.Text))
        {
            ShowError("Kurtarma kodunu gir.", recoveryCode);
            return;
        }
        if (AccountCredentials.NewPasswordError(password.Text) is { } passwordError)
        {
            ShowError(passwordError, password);
            return;
        }
        if (AccountCredentials.NormalizePassword(password.Text) != AccountCredentials.NormalizePassword(confirmation.Text))
        {
            ShowError("Girdiğin şifreler eşleşmiyor.", confirmation);
            return;
        }

        string? code = null;
        if (!StockUi.TryData(this, () => code = recovering
            ? accounts.ResetPassword(name, recoveryCode!.Text, password.Text)
            : accounts.CreateInitialAccount(name, password.Text)))
            return;

        if (code is null)
        {
            ShowError(recovering
                ? "Kullanıcı adı veya kod geçersiz. Birden fazla denediysen bir dakika bekle."
                : "Yönetici hesabı zaten oluşturulmuş. Giriş ekranına dön.", (Control?)recoveryCode ?? username);
            return;
        }

        SavedUsername = name;
        password.Clear();
        confirmation.Clear();
        recoveryCode?.Clear();
        ShowRecoveryCode(code);
    }

    private void ShowRecoveryCode(string code)
    {
        var codeField = StockUi.Input("Yeni kurtarma kodu", "");
        codeField.ReadOnly = true;
        codeField.Text = code;
        var done = StockUi.Button("Kodu Kaydettim", () => DialogResult = DialogResult.OK, StockStyle.Primary);
        AcceptButton = null;
        CancelButton = null;
        ControlBox = false;
        Text = "MediStock - Kurtarma kodu";
        var instruction = StockUi.Muted("Kodu güvenli bir yerde sakla. Bu kod yalnızca bu ekranda gösterilir.", 16);
        instruction.MaximumSize = new Size(405, 0);
        ShowPage(StockUi.Heading("Kurtarma kodun"), instruction, StockUi.Field(codeField), done);
        StockUi.ApplyCaption(this, theme);
        codeField.Focus();
        codeField.SelectAll();
    }

    private void ShowPage(params Control[] controls)
    {
        if (content.Controls.Count != 0)
            content.Controls[0].Dispose();
        var page = StockUi.Stack(controls);
        page.Padding = new Padding(21);
        content.Controls.Add(page);
        content.AutoScrollPosition = Point.Empty;
        StockUi.ApplyTheme(this, theme);
    }

    private void ShowError(string message, Control field)
    {
        error.Text = message;
        error.Visible = true;
        field.Focus();
    }
}
