using System.Threading.Tasks;
using Aperture_CRM.Forms.Base;

namespace Aperture_CRM.Forms.Views
{
    /// <summary>Super Admin landing view until the Final Lab builds Companies and the master dashboard.</summary>
    public partial class PlatformPlaceholderView : ViewBase
    {
        public PlatformPlaceholderView()
        {
            InitializeComponent();
        }

        protected override Task OnFirstShownAsync() => Task.CompletedTask;
    }
}
