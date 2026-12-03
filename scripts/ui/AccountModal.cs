using Godot;
using Veilbound.Systems;

namespace Veilbound.UI;

/// <summary>
/// Gothic Soul Ledger account modal handling User Registration, Sign In,
/// Account Profile management (username & password updates), and Guest continuation.
/// </summary>
public partial class AccountModal : Control
{
    private PanelContainer _panel;
    private Label _headerTitle;
    private Label _headerSubtitle;
    private Label _feedbackLabel;

    // ── Auth View (Sign In / Register) ──
    private VBoxContainer _authView;
    private Button _loginTabBtn;
    private Button _registerTabBtn;
    private LineEdit _usernameInput;
    private LineEdit _passwordInput;
    private VBoxContainer _confirmGroup;
    private LineEdit _confirmPasswordInput;
    private Button _submitAuthBtn;
    private Button _guestBtn;

    // ── Profile View (Signed In) ──
    private VBoxContainer _profileView;
    private Label _profileStatsLabel;
    private LineEdit _renameInput;
    private Button _renameBtn;
    private LineEdit _curPassInput;
    private LineEdit _newPassInput;
    private LineEdit _confirmNewPassInput;
    private Button _changePassBtn;
    private Button _logoutBtn;
    private Button _closeProfileBtn;

    private bool _isRegisterMode = false;

    [Signal] public delegate void ClosedEventHandler();

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        _panel = GetNodeOrNull<PanelContainer>("%AccountPanel");
        _headerTitle = GetNode<Label>("%AccountTitleLabel");
        _headerSubtitle = GetNode<Label>("%AccountSubtitleLabel");
        _feedbackLabel = GetNode<Label>("%FeedbackLabel");

        _authView = GetNode<VBoxContainer>("%AuthView");
        _loginTabBtn = GetNode<Button>("%LoginTabBtn");
        _registerTabBtn = GetNode<Button>("%RegisterTabBtn");
        _usernameInput = GetNode<LineEdit>("%UsernameInput");
        _passwordInput = GetNode<LineEdit>("%PasswordInput");
        _confirmGroup = GetNode<VBoxContainer>("%ConfirmPasswordGroup");
        _confirmPasswordInput = GetNode<LineEdit>("%ConfirmPasswordInput");
        _submitAuthBtn = GetNode<Button>("%SubmitAuthBtn");
        _guestBtn = GetNode<Button>("%GuestBtn");

        _profileView = GetNode<VBoxContainer>("%ProfileView");
        _profileStatsLabel = GetNode<Label>("%ProfileStatsLabel");
        _renameInput = GetNode<LineEdit>("%RenameInput");
        _renameBtn = GetNode<Button>("%RenameBtn");
        _curPassInput = GetNode<LineEdit>("%CurPassInput");
        _newPassInput = GetNode<LineEdit>("%NewPassInput");
        _confirmNewPassInput = GetNode<LineEdit>("%ConfirmNewPassInput");
        _changePassBtn = GetNode<Button>("%ChangePassBtn");
        _logoutBtn = GetNode<Button>("%LogoutBtn");
        _closeProfileBtn = GetNode<Button>("%CloseProfileBtn");

        StyleUiElements();

        _loginTabBtn.Pressed += () => SetAuthTab(registerMode: false);
        _registerTabBtn.Pressed += () => SetAuthTab(registerMode: true);
        _submitAuthBtn.Pressed += OnAuthSubmitted;
        _guestBtn.Pressed += OnGuestOrClosePressed;

        _usernameInput.TextSubmitted += _ => _passwordInput.GrabFocus();
        _passwordInput.TextSubmitted += _ =>
        {
            if (_isRegisterMode) _confirmPasswordInput.GrabFocus();
            else OnAuthSubmitted();
        };
        _confirmPasswordInput.TextSubmitted += _ => OnAuthSubmitted();

        _renameBtn.Pressed += OnRenamePressed;
        _changePassBtn.Pressed += OnChangePasswordPressed;
        _logoutBtn.Pressed += OnLogoutPressed;
        _closeProfileBtn.Pressed += Close;

        Visible = false;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible) return;
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            OnGuestOrClosePressed();
        }
    }

    public void Open(bool startOnRegister = false)
    {
        ClearInputs();
        ClearFeedback();
        RefreshView(startOnRegister);

        Visible = true;
        Modulate = new Color(1, 1, 1, 0);
        var tween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
        tween.TweenProperty(this, "modulate:a", 1.0f, 0.20f);
    }

    public void Close()
    {
        Visible = false;
        EmitSignal(SignalName.Closed);
    }

    private void RefreshView(bool startOnRegister = false)
    {
        var db = DatabaseManager.Instance;
        bool signedIn = db != null && db.IsAuthenticated;

        _authView.Visible = !signedIn;
        _profileView.Visible = signedIn;

        if (signedIn)
        {
            var user = db.CurrentUser;
            _headerTitle.Text = $"✦ SOUL LEDGER · {user.Username.ToUpper()} ✦";
            _headerSubtitle.Text = "Manage your vessel profile, credentials, and career records";
            _profileStatsLabel.Text =
                $"Best Score: {user.BestScore:N0}   ·   Deepest Floor: {user.BestFloor}\n" +
                $"Total Descents: {user.TotalRuns}   ·   Foes Vanquished: {user.TotalKills}";
            _renameInput.Text = user.Username;
            _closeProfileBtn.GrabFocus();
        }
        else
        {
            _headerTitle.Text = "✦ SOUL LEDGER ✦";
            _headerSubtitle.Text = "Sign in or register to record High Scores on the Hall of Souls";
            _guestBtn.Text = (db != null && db.HasDismissedAuthPrompt)
                ? "✕ Cancel (Remain Guest)"
                : "▸ Continue as Guest (Scores Not Saved)";
            SetAuthTab(startOnRegister);
            _usernameInput.GrabFocus();
        }
    }

    private void SetAuthTab(bool registerMode)
    {
        _isRegisterMode = registerMode;
        _confirmGroup.Visible = registerMode;
        _submitAuthBtn.Text = registerMode ? "▸ FORGE ACCOUNT (REGISTER)" : "▸ ENTER THE VEIL (SIGN IN)";
        ClearFeedback();

        StyleTabButton(_loginTabBtn, active: !registerMode);
        StyleTabButton(_registerTabBtn, active: registerMode);
    }

    private void OnAuthSubmitted()
    {
        var db = DatabaseManager.Instance;
        if (db == null)
        {
            ShowFeedback("Database service unavailable.", isError: true);
            return;
        }

        AuthResult result = _isRegisterMode
            ? db.RegisterUser(_usernameInput.Text, _passwordInput.Text, _confirmPasswordInput.Text)
            : db.LoginUser(_usernameInput.Text, _passwordInput.Text);

        if (!result.Success)
        {
            ShowFeedback(result.Message, isError: true);
            return;
        }

        ShowFeedback(result.Message, isError: false);
        Close();
    }

    private void OnGuestOrClosePressed()
    {
        var db = DatabaseManager.Instance;
        if (db != null && !db.IsAuthenticated)
        {
            db.ContinueAsGuest();
        }
        Close();
    }

    private void OnRenamePressed()
    {
        var db = DatabaseManager.Instance;
        if (db == null) return;

        var res = db.UpdateUsername(_renameInput.Text);
        ShowFeedback(res.Message, isError: !res.Success);
        if (res.Success) RefreshView();
    }

    private void OnChangePasswordPressed()
    {
        var db = DatabaseManager.Instance;
        if (db == null) return;

        var res = db.ChangePassword(_curPassInput.Text, _newPassInput.Text, _confirmNewPassInput.Text);
        ShowFeedback(res.Message, isError: !res.Success);
        if (res.Success)
        {
            _curPassInput.Clear();
            _newPassInput.Clear();
            _confirmNewPassInput.Clear();
        }
    }

    private void OnLogoutPressed()
    {
        DatabaseManager.Instance?.LogoutUser();
        ClearInputs();
        RefreshView(startOnRegister: false);
        ShowFeedback("Signed out of Soul Ledger.", isError: false);
    }

    private void ClearInputs()
    {
        _usernameInput?.Clear();
        _passwordInput?.Clear();
        _confirmPasswordInput?.Clear();
        _curPassInput?.Clear();
        _newPassInput?.Clear();
        _confirmNewPassInput?.Clear();
    }

    private void ClearFeedback()
    {
        if (_feedbackLabel != null)
        {
            _feedbackLabel.Visible = false;
            _feedbackLabel.Text = string.Empty;
        }
    }

    private void ShowFeedback(string message, bool isError)
    {
        if (_feedbackLabel == null) return;
        _feedbackLabel.Text = isError ? $"⚠ {message}" : $"✦ {message}";
        _feedbackLabel.AddThemeColorOverride(
            "font_color",
            isError ? new Color(0.96f, 0.34f, 0.40f) : new Color(0.36f, 0.92f, 0.56f)
        );
        _feedbackLabel.Visible = !string.IsNullOrEmpty(message);
    }

    private void StyleUiElements()
    {
        if (_panel != null)
        {
            var panelBox = AtmosphereGenerator.CreateGothicStyleBox(
                new Color(0.07f, 0.05f, 0.11f, 0.97f),
                new Color(0.75f, 0.62f, 0.30f, 0.88f),
                2.0f,
                6.0f
            );
            _panel.AddThemeStyleboxOverride("panel", panelBox);
        }

        foreach (var input in new[] { _usernameInput, _passwordInput, _confirmPasswordInput, _renameInput, _curPassInput, _newPassInput, _confirmNewPassInput })
        {
            StyleLineEdit(input);
        }

        StyleGothicButton(_submitAuthBtn, new Color(0.85f, 0.70f, 0.28f));
        StyleGothicButton(_guestBtn, new Color(0.45f, 0.40f, 0.58f));
        StyleGothicButton(_renameBtn, new Color(0.38f, 0.75f, 0.92f));
        StyleGothicButton(_changePassBtn, new Color(0.38f, 0.75f, 0.92f));
        StyleGothicButton(_logoutBtn, new Color(0.88f, 0.32f, 0.36f));
        StyleGothicButton(_closeProfileBtn, new Color(0.75f, 0.65f, 0.35f));
    }

    private static void StyleLineEdit(LineEdit edit)
    {
        if (edit == null) return;
        var normal = AtmosphereGenerator.CreateGothicStyleBox(new Color(0.04f, 0.03f, 0.07f, 0.95f), new Color(0.34f, 0.28f, 0.46f, 0.85f), 1.0f, 4.0f);
        var focus = AtmosphereGenerator.CreateGothicStyleBox(new Color(0.06f, 0.05f, 0.10f, 0.98f), new Color(0.90f, 0.76f, 0.34f, 0.95f), 1.5f, 4.0f);
        edit.AddThemeStyleboxOverride("normal", normal);
        edit.AddThemeStyleboxOverride("focus", focus);
        edit.AddThemeColorOverride("font_color", new Color(0.94f, 0.90f, 1.0f));
    }

    private static void StyleTabButton(Button btn, bool active)
    {
        if (btn == null) return;
        Color border = active ? new Color(0.95f, 0.80f, 0.35f, 0.95f) : new Color(0.30f, 0.26f, 0.40f, 0.65f);
        Color bg = active ? new Color(0.16f, 0.12f, 0.24f, 0.98f) : new Color(0.08f, 0.07f, 0.12f, 0.80f);
        var box = AtmosphereGenerator.CreateGothicStyleBox(bg, border, active ? 2.0f : 1.0f, 4.0f);
        btn.AddThemeStyleboxOverride("normal", box);
        btn.AddThemeStyleboxOverride("hover", box);
        btn.AddThemeStyleboxOverride("pressed", box);
        btn.AddThemeStyleboxOverride("focus", box);
        btn.AddThemeColorOverride("font_color", active ? new Color(1.0f, 0.90f, 0.45f) : new Color(0.68f, 0.64f, 0.78f));
    }

    private static void StyleGothicButton(Button btn, Color borderAccent)
    {
        if (btn == null) return;
        var normal = AtmosphereGenerator.CreateGothicStyleBox(new Color(0.11f, 0.09f, 0.16f, 0.95f), new Color(borderAccent.R, borderAccent.G, borderAccent.B, 0.75f), 1.5f, 4.0f);
        var hover = AtmosphereGenerator.CreateGothicStyleBox(new Color(0.19f, 0.15f, 0.28f, 0.98f), borderAccent, 2.0f, 4.0f);
        btn.AddThemeStyleboxOverride("normal", normal);
        btn.AddThemeStyleboxOverride("hover", hover);
        btn.AddThemeStyleboxOverride("pressed", hover);
        btn.AddThemeStyleboxOverride("focus", hover);
        btn.AddThemeColorOverride("font_color", new Color(0.92f, 0.88f, 0.98f));
        btn.AddThemeColorOverride("font_hover_color", Colors.White);
    }
}
