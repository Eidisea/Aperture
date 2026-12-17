using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability;
using Aperture_CRM.Views.Shared.MessageStaff;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// U9 (redesign spec, Messages and notifications), the shell's part. After sign-in the shell asks the API whether it has
    /// messaging (backend step B1). If it does: the Messages row joins Work, the bell lists the user's notifications above
    /// the follow-up counts (unread with an amber dot, Mark all as read), notifications are checked every 15 seconds, and
    /// while Aperture is minimized new ones also show as Windows notifications through a tray icon (turned off from the
    /// avatar menu). If it doesn't, nothing here shows.
    /// </summary>
    public partial class MainShellForm
    {
        private readonly MessageStaffClient _messages = new MessageStaffClient();
        private Timer _notePoll;
        private NotifyIcon _tray;
        private int? _lastNoteId;
        private int _unreadNotes;

        private Button MakeNavRow(string name, string text)
        {
            var b = new Button
            {
                Name = name, Text = text, Tag = navFollowUps.Tag, Size = navFollowUps.Size, Margin = navFollowUps.Margin,
                Visible = false, TextAlign = navFollowUps.TextAlign, FlatStyle = navFollowUps.FlatStyle,
            };
            b.Click += nav_Click;
            flpTiles.Controls.Add(b);   // ShowNav moves rows between lists, so every row starts in the sidebar's list
            return b;
        }

        private async Task StartMessagingAsync()
        {
            if (!await MessageStaffClient.ProbeAsync() || IsDisposed) { Features.MessagingReady = false; return; }
            Features.MessagingReady = true;
            RebuildNav();
            BuildUserMenu();
            _notePoll = new Timer { Interval = MessageStaffClient.PollMs };
            _notePoll.Tick += async (s, e) => await PollNotificationsAsync();
            _notePoll.Start();
            await PollNotificationsAsync();
        }

        /// <summary>The sidebar again, now with Messages (the probe answers after the first layout).</summary>
        private void RebuildNav()
        {
            foreach (var label in _groupLabels) label.Dispose();
            _groupLabels.Clear();
            _navOrder.Clear();
            _tiles.Clear();
            ShowNav();
            UiTheme.Apply(flpTiles);
            if (_buttons.TryGetValue(Feature.Messages, out var row)) NavShell.SetNavIcon(row, Icons.Chat);
            LayoutSidebar();
            LayoutTopBar();
            if (_buttons.TryGetValue(_current, out var current)) UiTheme.SetCurrentNav(current);
        }

        private void StopMessaging()
        {
            _notePoll?.Stop();
            _notePoll?.Dispose();
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); _tray = null; }
        }

        // ---------------- polling ----------------
        private async Task PollNotificationsAsync()
        {
            if (!Features.MessagingReady || Services.Offline.Offline.IsOffline) return;
            try
            {
                var page = await _messages.NotificationsAsync(after: _lastNoteId, size: 20);
                if (IsDisposed || page == null) return;
                var fresh = page.Items.Where(n => _lastNoteId == null || n.NotificationId > _lastNoteId).ToList();
                var first = _lastNoteId == null;
                if (page.Items.Count > 0) _lastNoteId = Math.Max(_lastNoteId ?? 0, page.Items.Max(n => n.NotificationId));
                else if (_lastNoteId == null) _lastNoteId = 0;
                _unreadNotes = page.Unread;
                NavShell.SetBellDot(btnBell, _unreadNotes > 0 || (_counts?.Total ?? 0) > 0);
                if (!first) foreach (var n in fresh.Where(n => !n.Read).Take(3)) Toast(n);
                if (_buttons.TryGetValue(Feature.Messages, out var row))
                    UiTheme.SetNavBadge(row, page.Items.Count(n => !n.Read && (n.Kind == "Mention" || n.Kind == "Direct message")) is var m && m > 0 ? m.ToString("N0") : null);
            }
            catch (ApiException) { /* the next check tries again */ }
        }

        // ---------------- the bell ----------------
        private async Task<List<NotificationView>> LatestNotificationsAsync()
        {
            if (!Features.MessagingReady) return new List<NotificationView>();
            try { return (await _messages.NotificationsAsync(size: 8))?.Items ?? new List<NotificationView>(); }
            catch (ApiException) { return new List<NotificationView>(); }
        }

        private void AddNotificationLines(List<NotificationView> notes)
        {
            if (notes == null || notes.Count == 0) return;
            foreach (var n in notes)
            {
                var note = n;
                var item = new ToolStripMenuItem($"{n.Title}   {MessageStaffClient.When(n.CreatedAt)}", DotImage(n.Read ? Tokens.Line : Tokens.Amber), async (s, e) =>
                {
                    if (!note.Read) { try { await _messages.MarkNotificationsReadAsync(new[] { note.NotificationId }); } catch (ApiException) { } }
                    OpenLink(note);
                });
                if (!n.Read) item.Font = UiTheme.Font(Tokens.BodyStrong, this);
                _bellMenu.Items.Add(item);
            }
            if (notes.Any(n => !n.Read))
                _bellMenu.Items.Add("Mark all as read", null, async (s, e) =>
                {
                    try { await _messages.MarkAllNotificationsReadAsync(); _unreadNotes = 0; NavShell.SetBellDot(btnBell, (_counts?.Total ?? 0) > 0); }
                    catch (ApiException) { }
                });
            _bellMenu.Items.Add(new ToolStripSeparator());
        }

        /// <summary>Each notification opens its record: a message opens Messages, the others their own panel.</summary>
        private void OpenLink(NotificationView n)
        {
            var link = n.Link;
            if (n.Kind == "Mention" || n.Kind == "Direct message" || link?.Kind == "Message") { Open(Feature.Messages); return; }
            if (link == null) return;
            switch (link.Kind)
            {
                case "Customer": OpenPanel(new CustomerPanel(link.Id)); break;
                case "Complaint": OpenPanel(new InteractionPanel(InteractionPanel.Complaint, link.Id)); break;
                case "Inquiry": OpenPanel(new InteractionPanel(InteractionPanel.Inquiry, link.Id)); break;
                case "Item": OpenPanel(new ItemPanel(link.Id)); break;
                case "Action": OpenPanel(new ActionPanel(link.Id)); break;
            }
        }

        // ---------------- Windows notifications ----------------
        private static string PrefsFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aperture CRM", "notifications.txt");

        /// <summary>On unless turned off in the avatar menu (kept per Windows user).</summary>
        private static bool WindowsNotificationsOn
        {
            get { try { return !File.Exists(PrefsFile) || File.ReadAllText(PrefsFile).Trim() != "off"; } catch (IOException) { return true; } catch (UnauthorizedAccessException) { return true; } }
            set
            {
                try { Directory.CreateDirectory(Path.GetDirectoryName(PrefsFile)); File.WriteAllText(PrefsFile, value ? "on" : "off"); }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }

        private ToolStripMenuItem WindowsNotificationsItem()
        {
            var item = new ToolStripMenuItem("Windows notifications") { Checked = WindowsNotificationsOn, CheckOnClick = true };
            item.CheckedChanged += (s, e) => WindowsNotificationsOn = item.Checked;
            return item;
        }

        /// <summary>A Windows notification for a new one, only while Aperture is minimized (otherwise the bell's dot says it).</summary>
        private void Toast(NotificationView n)
        {
            if (WindowState != FormWindowState.Minimized || !WindowsNotificationsOn) return;
            if (_tray == null)
            {
                _tray = new NotifyIcon { Icon = Icon ?? SystemIcons.Application, Text = "Aperture CRM", Visible = true };
                _tray.BalloonTipClicked += (s, e) => { WindowState = FormWindowState.Normal; Activate(); if (_tray.Tag is NotificationView last) OpenLink(last); };
                _tray.DoubleClick += (s, e) => { WindowState = FormWindowState.Normal; Activate(); };
            }
            _tray.Tag = n;
            _tray.ShowBalloonTip(5000, n.Kind, n.Title, ToolTipIcon.None);
        }
    }
}
