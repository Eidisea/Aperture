using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Services.Offline;

namespace Aperture_CRM.Controllers
{
    /// <summary>
    /// Offline mode (Revisions R1): starting and stopping the sync, its state for the shell, and the records saved on this
    /// computer for Sync issues (MainShellForm, SyncIssuesPanel).
    /// </summary>
    public sealed class SyncController
    {
        public SyncController() { }

        public event Action StateChanged
        {
            add => Offline.StateChanged += value;
            remove => Offline.StateChanged -= value;
        }

        public void Start() => Offline.Start();
        public void Stop() => Offline.Stop();
        public bool IsStarted => Offline.IsStarted;
        public bool IsOffline => Offline.IsOffline;
        public int WaitingCount => Offline.WaitingCount;
        public int IssueCount => Offline.IssueCount;
        public (int Waiting, int Issues) Counts() => Offline.Counts();
        public string LastSyncMessage => Offline.LastSyncMessage;

        /// <summary>"Sale · Bianca Reyes · Lens pen", "Contact · Ana Cruz · 0917 555 0142".</summary>
        public static string Describe(OfflineRow r)
        {
            var s = Offline.SummaryOf(r);
            switch (r.Kind)
            {
                case "contact": return $"Contact · {s["name"]} · {s["mobile"]}";
                case "sale": return $"Sale · {s["customerName"]} · {s["items"]} · ₱{((decimal?)s["total"] ?? 0m).ToString("#,##0.00", CultureInfo.InvariantCulture)}";
                default: return $"{s["type"]} · {s["customerName"]} · {s["text"]}";
            }
        }

        /// <summary>Records the server refused, each with Fix and Discard.</summary>
        public List<SyncIssueRow> IssueRows() => OfflineStore.AllRows("Issue").Select(r => new SyncIssueRow
        {
            Source = r, Saved = Saved(r), What = Describe(r), Problem = r.LastError, Fix = "Fix", Discard = "Discard"
        }).ToList();

        /// <summary>Records still waiting to upload.</summary>
        public List<SyncIssueRow> WaitingRows() => OfflineStore.AllRows("Waiting").Select(r => new SyncIssueRow { Source = r, Saved = Saved(r), What = Describe(r) }).ToList();

        /// <summary>Drops a refused record from the queue; it stays in offline.db, marked Discarded.</summary>
        public void Discard(OfflineRow row) => Offline.Discard(row);

        private static string Saved(OfflineRow r) => r.CreatedAt.ToString("MMM d, h:mm tt", CultureInfo.InvariantCulture);
    }
}
