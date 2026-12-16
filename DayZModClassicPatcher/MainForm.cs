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
        readonly Button _playDayz = new Button();
        readonly Button _playEpoch = new Button();

        public MainForm()
        {
            Text = "DayZ Classic Patcher";
            Font = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(860, 560);
            MinimumSize = new Size(720, 480);

            var intro = new Label
            {
                Dock = DockStyle.Top,
                Height = 96,
                Padding = new Padding(12, 12, 12, 0),
                Text = "Install Arma 2, Operation Arrowhead, and the free DayZ Mod in Steam, then press Patch. Patch fixes the game, downloads DayZ Epoch 1.0.7.1, and puts a shortcut for each game on the desktop. Play DayZ lists DayZ Mod servers. Play Epoch lists Epoch servers."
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
            _playDayz.Text = "Play DayZ";
            _playEpoch.Text = "Play Epoch";
            _check.Width = 90;
            _patch.Width = 90;
            _playDayz.Width = 110;
            _playEpoch.Width = 110;
            _check.Height = 28;
            _patch.Height = 28;
            _playDayz.Height = 28;
            _playEpoch.Height = 28;
            _check.Click += OnCheck;
            _patch.Click += OnPatch;
            _playDayz.Click += OnPlayDayZ;
            _playEpoch.Click += OnPlayEpoch;
            buttons.Controls.Add(_check);
            buttons.Controls.Add(_patch);
            buttons.Controls.Add(_playDayz);
            buttons.Controls.Add(_playEpoch);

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

        async void OnPlayDayZ(object sender, EventArgs e)
        {
            await RunPlay(PatchWork.PlayDayZ);
        }

        async void OnPlayEpoch(object sender, EventArgs e)
        {
            await RunPlay(PatchWork.PlayEpoch);
        }

        async Task RunPlay(Action<Action<string>> play)
        {
            SetBusy(true);
            try
            {
                await Task.Run(() => play(WriteLog));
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
            _playDayz.Enabled = !busy;
            _playEpoch.Enabled = !busy;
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
