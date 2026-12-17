using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;

namespace Aperture_CRM.Views.Shared.Auth
{
    /// <summary>
    /// Phase B: Auditable clickwrap modal shown right after login whenever MustAcceptTerms is true.
    /// Displays the RA 10173 / Acceptable Use summary bullets, expandable full policy text,
    /// required agreement checkbox, Accept & Continue primary button, and Decline & Sign Out secondary button.
    /// </summary>
    public sealed class TermsAcceptanceDialog : Form
    {
        private readonly SessionClient _client;
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblMeta = new Label();
        private readonly TextBox _txtSummary = new TextBox();
        private readonly LinkLabel _lnkExpand = new LinkLabel();
        private readonly TextBox _txtFull = new TextBox();
        private readonly CheckBox _chkAgree = new CheckBox();
        private readonly Label _lblError = new Label();
        private readonly Button _btnDecline = new Button();
        private readonly Button _btnAccept = new Button();

        private TermsVersionView _terms;
        private bool _expanded;

        public TermsAcceptanceDialog(SessionClient client)
        {
            _client = client;
            Text = "Terms of Service & Data Privacy";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Tokens.Surface;
            ClientSize = new Size(560, 420);

            BuildLayout();
            UiTheme.Apply(this);
            Shown += async (s, e) => await LoadTermsAsync();
        }

        private void BuildLayout()
        {
            _lblTitle.Text = "Terms of Service & RA 10173 Data Privacy Policy";
            _lblTitle.Font = new Font(Tokens.Inter, 13f, FontStyle.Bold);
            _lblTitle.ForeColor = Tokens.Text;
            _lblTitle.Location = new Point(24, 20);
            _lblTitle.Size = new Size(592, 26);

            _lblMeta.Text = "Loading active policy version...";
            _lblMeta.Font = new Font(Tokens.Inter, 9f);
            _lblMeta.ForeColor = Tokens.Muted;
            _lblMeta.Location = new Point(24, 48);
            _lblMeta.Size = new Size(592, 18);

            _txtSummary.Multiline = true;
            _txtSummary.ReadOnly = true;
            _txtSummary.BorderStyle = BorderStyle.FixedSingle;
            _txtSummary.BackColor = Tokens.Page;
            _txtSummary.ForeColor = Tokens.Text;
            _txtSummary.Font = new Font(Tokens.Inter, 9.5f);
            _txtSummary.ScrollBars = ScrollBars.Vertical;
            _txtSummary.Location = new Point(24, 76);
            _txtSummary.Size = new Size(592, 148);

            _lnkExpand.Text = "Show full policy text";
            _lnkExpand.AutoSize = true;
            _lnkExpand.LinkColor = Tokens.AmberText;
            _lnkExpand.Location = new Point(24, 232);
            _lnkExpand.Click += (s, e) => ToggleExpanded();

            _txtFull.Multiline = true;
            _txtFull.ReadOnly = true;
            _txtFull.Visible = false;
            _txtFull.BorderStyle = BorderStyle.FixedSingle;
            _txtFull.BackColor = Tokens.Page;
            _txtFull.ForeColor = Tokens.Text;
            _txtFull.Font = new Font(Tokens.Inter, 9f);
            _txtFull.ScrollBars = ScrollBars.Vertical;
            _txtFull.Location = new Point(24, 256);
            _txtFull.Size = new Size(592, 160);

            _chkAgree.Text = "I have read and agree to the Aperture CRM Terms of Service and RA 10173 Data Privacy Policy";
            _chkAgree.UseMnemonic = false;
            _chkAgree.AutoSize = false;
            _chkAgree.Font = new Font(Tokens.Inter, 9.2f, FontStyle.Regular);
            _chkAgree.ForeColor = Tokens.Text;
            _chkAgree.Size = new Size(592, 36);
            _chkAgree.CheckedChanged += (s, e) => _btnAccept.Enabled = _chkAgree.Checked && _terms != null;

            _lblError.ForeColor = Tokens.Danger;
            _lblError.Font = new Font(Tokens.Inter, 8.8f);
            _lblError.Size = new Size(592, 20);
            _lblError.Visible = false;

            _btnDecline.Text = "Decline && Sign Out";
            _btnDecline.UseMnemonic = false;
            _btnDecline.Tag = "secondary";
            _btnDecline.Size = new Size(156, 36);
            _btnDecline.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            _btnAccept.Text = "Accept && Continue";
            _btnAccept.UseMnemonic = false;
            _btnAccept.Tag = "primary";
            _btnAccept.Enabled = false;
            _btnAccept.Size = new Size(168, 36);
            _btnAccept.Click += async (s, e) => await AcceptAsync();

            Controls.AddRange(new Control[] { _lblTitle, _lblMeta, _txtSummary, _lnkExpand, _txtFull, _chkAgree, _lblError, _btnDecline, _btnAccept });
            PositionFooter();
        }

        private void ToggleExpanded()
        {
            _expanded = !_expanded;
            _txtFull.Visible = _expanded;
            _lnkExpand.Text = _expanded ? "Hide full policy text" : "Show full policy text";
            PositionFooter();
        }

        private void PositionFooter()
        {
            var y = _expanded ? _txtFull.Bottom + 12 : _lnkExpand.Bottom + 14;
            _chkAgree.Location = new Point(24, y);
            _lblError.Location = new Point(24, _chkAgree.Bottom + 4);
            var btnY = _lblError.Bottom + 10;
            _btnAccept.Location = new Point(616 - _btnAccept.Width, btnY);
            _btnDecline.Location = new Point(_btnAccept.Left - 12 - _btnDecline.Width, btnY);
            ClientSize = new Size(640, _btnAccept.Bottom + 20);
        }

        private async Task LoadTermsAsync()
        {
            UseWaitCursor = true;
            try
            {
                _terms = await _client.GetCurrentTermsAsync();
                if (IsDisposed) return;
                if (_terms == null)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                    return;
                }
                _lblTitle.Text = _terms.Title;
                _lblMeta.Text = $"Version {_terms.VersionCode} · Effective {_terms.EffectiveAt:MMM d, yyyy}";
                _txtSummary.Text = (_terms.SummaryBullets ?? "").Replace("\n", Environment.NewLine);
                _txtFull.Text = (_terms.ContentMarkdown ?? "").Replace("\n", Environment.NewLine);
                _btnAccept.Enabled = _chkAgree.Checked;
            }
            catch (ApiException ex)
            {
                if (IsDisposed) return;
                _lblError.Text = ex.Message;
                _lblError.Visible = true;
            }
            finally { if (!IsDisposed) UseWaitCursor = false; }
        }

        private async Task AcceptAsync()
        {
            if (_terms == null || !_chkAgree.Checked) return;
            _btnAccept.Enabled = false;
            _btnDecline.Enabled = false;
            _lblError.Visible = false;
            UseWaitCursor = true;
            try
            {
                await _client.AcceptTermsAsync(_terms.VersionCode);
                if (IsDisposed) return;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ApiException ex)
            {
                if (IsDisposed) return;
                _lblError.Text = ex.Message;
                _lblError.Visible = true;
                _btnAccept.Enabled = true;
                _btnDecline.Enabled = true;
            }
            finally { if (!IsDisposed) UseWaitCursor = false; }
        }
    }
}
