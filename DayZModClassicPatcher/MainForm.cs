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
        readonly Button _patchStock = new Button();
        readonly Button _patchDgo = new Button();
        readonly Button _playDayz = new Button();
        readonly Button _playEpoch = new Button();
        bool _patching;

        public MainForm()
        {
            Text = "DayZ Classic Patcher " + PatchUpdate.DisplayVersion;
            Font = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(920, 660);
            MinimumSize = new Size(780, 560);

            var note = new Label
            {
                Dock = DockStyle.Top,
                Height = 64,
                Padding = new Padding(12, 10, 12, 0),
                Text = "Keep this program. It checks for an update every time it opens, and a newer copy installs itself. Later fixes are delivered here. If the program is deleted, the next fix has to be downloaded by hand."
            };
            var intro = new Label
            {
                Dock = DockStyle.Top,
                Height = 112,
                Padding = new Padding(12, 12, 12, 0),
                Text = "Install Arma 2, Operation Arrowhead, and the free DayZ Mod in Steam. Stock Epoch installs the official DayZ Epoch 1.0.7.1 client, which a normal Epoch server accepts. DGO Epoch installs that client, then replaces dayz_code.pbo with the DGO Edition pack. A normal Epoch server rejects the DGO file. Both buttons fix the game and put a shortcut for each game on the desktop."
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
            _patchStock.Text = "Stock Epoch";
            _patchDgo.Text = "DGO Epoch";
            _playDayz.Text = "Play DayZ";
            _playEpoch.Text = "Play Epoch";
            _check.Width = 90;
            _patchStock.Width = 120;
            _patchDgo.Width = 120;
            _playDayz.Width = 110;
            _playEpoch.Width = 110;
            _check.Height = 28;
            _patchStock.Height = 28;
            _patchDgo.Height = 28;
            _playDayz.Height = 28;
            _playEpoch.Height = 28;
            _check.Click += OnCheck;
            _patchStock.Click += OnStock;
            _patchDgo.Click += OnDgo;
            _playDayz.Click += OnPlayDayZ;
            _playEpoch.Click += OnPlayEpoch;
            buttons.Controls.Add(_check);
            buttons.Controls.Add(_patchStock);
            buttons.Controls.Add(_patchDgo);
            buttons.Controls.Add(_playDayz);
            buttons.Controls.Add(_playEpoch);

            Controls.Add(_checks);
            Controls.Add(wiki);
            Controls.Add(intro);
            Controls.Add(note);
            Controls.Add(buttons);
            Controls.Add(_log);

            Load += OnLoad;
        }

        async void OnLoad(object sender, EventArgs e)
        {
            RefreshChecks();
            await CheckForUpdate();
        }

        async Task CheckForUpdate()
        {
            PatchUpdate.Offer offer;
            try
            {
                offer = await Task.Run(() => PatchUpdate.FindNewer());
            }
            catch (Exception ex)
            {
                WriteLog("A patcher update could not be checked. This copy is " + PatchUpdate.DisplayVersion + ". " + ex.Message);
                return;
            }

            if (offer == null)
            {
                WriteLog("This copy is " + PatchUpdate.DisplayVersion + ". No newer patcher is published.");
                return;
            }

            if (_patching)
            {
                WriteLog("Patcher " + offer.Tag + " is published. It will install the next time this program opens.");
                return;
            }

            SetBusy(true);
            try
            {
                WriteLog("Patcher " + offer.Tag + " is published. Downloading it. This window will close, and the new copy will open.");
                string file = await Task.Run(() => PatchUpdate.Download(offer));
                PatchUpdate.StartReplace(file);
                Close();
            }
            catch (Exception ex)
            {
                WriteLog("The patcher update could not be installed. " + ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        void OnCheck(object sender, EventArgs e)
        {
            RefreshChecks();
            WriteLog("Checked the local install.");
        }

        async void OnStock(object sender, EventArgs e)
        {
            await RunPatch(false);
        }

        async void OnDgo(object sender, EventArgs e)
        {
            await RunPatch(true);
        }

        async Task RunPatch(bool dgoEdition)
        {
            _patching = true;
            SetBusy(true);
            try
            {
                await Task.Run(() => PatchWork.Patch(WriteLog, dgoEdition));
            }
            catch (Exception ex)
            {
                WriteLog(ex.Message);
            }
            finally
            {
                _patching = false;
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
            _patching = true;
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
                _patching = false;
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
            _patchStock.Enabled = !busy;
            _patchDgo.Enabled = !busy;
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
