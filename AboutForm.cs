using System;
using System.Reflection;
using System.Windows.Forms;

namespace WebSplit
{
    public partial class AboutForm : Form
    {
        public AboutForm()
        {
            InitializeComponent();
            lblVersion.Text = "Sürüm: " + GetVersion();
        }

        private static string GetVersion()
        {
            try
            {
                var v = Assembly.GetExecutingAssembly().GetName().Version;
                return v == null ? "-" : v.ToString();
            }
            catch
            {
                return "-";
            }
        }
    }
}

