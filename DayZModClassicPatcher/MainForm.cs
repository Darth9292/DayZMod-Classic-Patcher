using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DayZModClassicPatcher
{
    internal sealed class MainForm : Form
    {
        readonly ListBox _checks = new ListBox();
        readonly TextBox _log = new TextBox();
        readonly Button _check = new Button();
        readonly Button _patch = new Button();
        readonly Button _play = new Button();

        public MainForm()
        {
            Text = "DayZ Mod Classic Patcher";
            Font = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 560);
            MinimumSize = new Size(640, 480);

            var intro = new Label
            {
                Dock = DockStyle.Top,
                Height = 72,
                Padding = new Padding(12, 12, 12, 0),
                Text = "Install Arma 2, Operation Arrowhead, and the free DayZ Mod in Steam, then press Patch. Patch also installs Bohemia's Windows 11 BattlEye launcher."
            };
            var wiki = new LinkLabel
            {
                Dock = DockStyle.Top,
                Height = 28,
                Padding = new Padding(12, 4, 12, 0),
                Text = "Bohemia Windows 10/11 installation guide"
            };
            wiki.LinkClicked += (sender, args) => Process.Start("https://community.bistudio.com/wiki/Arma_2:_Operation_Arrowhead:_Windows_10/11_Installation");

            _checks.Dock = DockStyle.Fill;
            _checks.IntegralHeight = false;
            _checks.HorizontalScrollbar = true;

            _log.Dock = DockStyle.Bottom;
            _log.Height = 160;
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.HideSelection = false;

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                Padding = new Padding(12, 8, 12, 8),
                FlowDirection = FlowDirection.LeftToRight
            };
            _check.Text = "Check";
            _patch.Text = "Patch";
            _play.Text = "Play";
            _check.Width = 100;
            _patch.Width = 100;
            _play.Width = 100;
            _check.Height = 28;
            _patch.Height = 28;
            _play.Height = 28;
            _check.Click += OnCheck;
            _patch.Click += OnPatch;
            _play.Click += OnPlay;
            buttons.Controls.Add(_check);
            buttons.Controls.Add(_patch);
            buttons.Controls.Add(_play);

            Controls.Add(_checks);
            Controls.Add(wiki);
            Controls.Add(intro);
            Controls.Add(buttons);
            Controls.Add(_log);

            Load += (sender, args) => RefreshChecks();
        }

        void OnCheck(object sender, EventArgs e)
        {
            RefreshChecks();
            WriteLog("Checked the local install.");
        }

        async void OnPatch(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                await Task.Run(() => PatchWork.Patch(WriteLog));
            }
            catch (Exception ex)
            {
                WriteLog(ex.Message);
            }
            finally
            {
                SetBusy(false);
                RefreshChecks();
            }
        }

        async void OnPlay(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                await Task.Run(() => PatchWork.Play(WriteLog));
            }
            catch (Exception ex)
            {
                WriteLog(ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        void RefreshChecks()
        {
            try
            {
                _checks.Items.Clear();
                foreach (string line in PatchWork.Check())
                    _checks.Items.Add(line);
            }
            catch (Exception ex)
            {
                _checks.Items.Add(ex.Message);
            }
        }

        void SetBusy(bool busy)
        {
            _check.Enabled = !busy;
            _patch.Enabled = !busy;
            _play.Enabled = !busy;
            UseWaitCursor = busy;
        }

        void WriteLog(string line)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(WriteLog), line);
                return;
            }
            _log.AppendText(line + Environment.NewLine);
        }
    }
}
