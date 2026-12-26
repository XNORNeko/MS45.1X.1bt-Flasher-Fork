using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.ComponentModel;
using System.IO;
using Microsoft.Win32;
using System.Runtime.InteropServices;

using EdiabasLib;

namespace MS45_Flasher
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        static extern EXECUTION_STATE SetThreadExecutionState(EXECUTION_STATE esFlags);

        [FlagsAttribute]
        public enum EXECUTION_STATE : uint
        {
            ES_AWAYMODE_REQUIRED = 0x00000040,
            ES_CONTINUOUS = 0x80000000,
            ES_DISPLAY_REQUIRED = 0x00000002,
            ES_SYSTEM_REQUIRED = 0x00000001
            // Legacy flag, should not be used.
            // ES_USER_PRESENT = 0x00000004
        }

        internal static Func<string, string, MessageBoxButton, MessageBoxImage, MessageBoxResult> ShowBox =
            (text, title, buttons, image) => MessageBox.Show(text, title, buttons, image, buttons == MessageBoxButton.YesNo ? MessageBoxResult.No : MessageBoxResult.OK);
        internal static Func<string, string> AskSaveName = AskSaveNameDialog;
        internal static Func<string, int> CableLatency = ComPorts.Latency;

        const string FlashModeHelp = "The DME is not dead: it waits in flash mode and can be flashed again.\n" +
                                     "1. Leave the battery charger on. Do not close the flasher.\n" +
                                     "2. Ignition off for 30 seconds, then on again.\n" +
                                     "3. Click Identify DME, then flash again. If it does not identify, you can still press the flash button.\n" +
                                     "4. If it fails again, turn off Options > Fast Write.";

        bool busy = false;
        bool flashing = false;          //the window cannot be closed
        bool identified = false;
        bool flashFailed = false;       //allows a retry without identify
        bool tuneMissing = false;       //new program, but its tune is not flashed yet
        ProgramInfo dmeProgram = null;
        TuneInfo dmeTune = null;

        public MainWindow()
        {
            InitializeComponent();
            Closing += MainWindow_Closing;
            InitDiagnosis();
            FastWrite.IsChecked = Global.FastWrite;
            UpdateButtons();
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            if (flashing)
            {
                e.Cancel = true;
                Warn("The DME is being flashed. Wait until it is done.");
            }
            else if (tuneMissing && !AskYesNo("You flashed a program, but not its tune yet.\n\nDo not start the engine like this. Close anyway?"))
                e.Cancel = true;
        }

        private static string AskSaveNameDialog(string name)
        {
            SaveFileDialog saveFile = new SaveFileDialog();
            saveFile.FileName = name;
            saveFile.InitialDirectory = System.IO.Path.GetDirectoryName(System.AppDomain.CurrentDomain.BaseDirectory);
            saveFile.Filter = "Binary|*.bin|Original File|*.ori|All Files|*.*";
            return saveFile.ShowDialog() == true ? saveFile.FileName : null;
        }

        private void Status(string text)
        {
            this.Dispatcher.Invoke(() =>
            {
                statusTextBlock.Text = text;
            });
        }

        private void Warn(string text)
        {
            this.Dispatcher.Invoke(() => ShowBox(text, Global.Name, MessageBoxButton.OK, MessageBoxImage.Warning));
        }

        private void Stop(string status, string text)
        {
            Status(status);
            this.Dispatcher.Invoke(() => ShowBox(status + "\n\n" + text, Global.Name + " - stopped", MessageBoxButton.OK, MessageBoxImage.Error));
        }

        private static bool AskYesNo(string text)
        {
            return ShowBox(text, "Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
        }

        private void UpdateButtons()
        {
            bool full = FullBin_CheckBox.IsChecked == true;
            bool ready = !busy && (identified || flashFailed);

            IdentifyDME.IsEnabled = !busy;
            LoadSGBD.IsEnabled = !busy;
            ReadTune.IsEnabled = !busy && identified;
            LoadFile.IsEnabled = ready;
            LoadFile2.IsEnabled = ready && full;
            FullBin_CheckBox.IsEnabled = ready;
            FlashDME.IsEnabled = ready && Global.openedFlash != null && (!full || Global.openedMPC != null);
            PortBox.IsEnabled = !busy;
            ReadFaults.IsEnabled = !busy;
            ClearFaults.IsEnabled = !busy && faults != null;
            SaveFaults.IsEnabled = !busy && faults != null;
            ClearAdaptations.IsEnabled = !busy && AdaptationGroup.MaskOf(adaptations) != 0;
            AdaptationList.IsEnabled = SelectAll.IsEnabled = SelectNone.IsEnabled = !busy;
            FlashProgram.IsEnabled = ready && full && Global.openedFlash != null && Global.openedMPC != null;
        }

        private void SetBusy(bool isBusy, bool isFlashing)
        {
            busy = isBusy;
            FastWrite.IsEnabled = !isBusy;
            flashing = isBusy && isFlashing;
            UpdateButtons();
        }

        private void FastWrite_Click(object sender, RoutedEventArgs e)
        {
            Global.FastWrite = FastWrite.IsChecked;
            string state = Global.FastWrite ? "Fast Write is on" : "Fast Write is off";
            string problem = ComPorts.Save("FastWrite", Global.FastWrite ? "on" : "off");
            Status(problem == null ? state : state + " until you close the flasher. It was not saved: " + problem);
        }

        private void UnloadFiles()
        {
            Global.openedFlash = null;
            Global.openedMPC = null;
            UpdateButtons();
        }

        private void ClearScreen()
        {
            Tune_Box.ToolTip = null;
            Program_Box.Content = Tune_Box.Content = "";
            DMEType_Box.Content = HWRef_Box.Content = SWRef_Box.Content = programStatus_Box.Content = VIN_Box.Content = diagProtocol_Box.Content = "";
        }

        private void IdentifyDME_Click(object sender, RoutedEventArgs e)
        {
            Identify();
        }

        private bool Identify()
        {
            UpdateProgressBar(0);
            Status("Identifying");
            dmeProgram = null; //might be a different DME
            dmeTune = null;
            string problem;
            bool ok = IdentDME(out problem);
            if (!ok)
                Stop("Identify failed", problem);
            else
            {
                string why;
                Status(problem ?? "DME identified");
                if (Pair.Check(dmeProgram, dmeTune, out why) == Fit.Wrong)
                    Warn("Program and tune in this DME do not fit together.\n\n" + why + "\n\nFlash a program and a tune that belong together.");
            }
            return ok;
        }

        private void LoadSGBD_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog fileDialog = new OpenFileDialog();

            fileDialog.InitialDirectory = (Global.ecuPath);
            fileDialog.Filter = "SGBD File|*.prg";
            Nullable<bool> result = fileDialog.ShowDialog();
            if (result == true)
            {
                Global.ecuPath = System.IO.Path.GetDirectoryName(fileDialog.FileName);
                Global.sgbd = System.IO.Path.GetFileName(fileDialog.FileName);
            }

        }

        private void ReadTune_Click(object sender, RoutedEventArgs e)
        {
            ReadDME();
        }

        private void LoadFile_Click(object sender, RoutedEventArgs e)
        {
            UpdateProgressBar(0);
            string name = AskOpenName();
            if (name != null)
                LoadFile_1(name);
        }

        private void LoadFile2_Click(object sender, RoutedEventArgs e)
        {
            UpdateProgressBar(0);
            string name = AskOpenName();
            if (name != null)
                LoadFile_2(name);
        }

        private void FlashData_Click(object sender, RoutedEventArgs e)
        {
            FlashDME_Data();
        }

        private void FlashProgram_Click(object sender, RoutedEventArgs e)
        {
            Flashfull();
        }

        private void FullBin_CheckBox_Changed(object sender, RoutedEventArgs e)
        {
            UnloadFiles();
            UpdateProgressBar(0);
            statusTextBlock.Text = null;
        }

        private static string AskOpenName()
        {
            OpenFileDialog openFile = new OpenFileDialog();
            openFile.InitialDirectory = System.IO.Path.GetDirectoryName(System.AppDomain.CurrentDomain.BaseDirectory);
            openFile.Filter = "Binary|*.bin|Original File|*.ori|All Files|*.*";
            return openFile.ShowDialog() == true ? openFile.FileName : null;
        }


        //Returns false if the DME cannot be used. On success, problem lists the less important values that were not read.
        private bool IdentDME(out string problem)
        {
            const string NotRead = "not read";
            string DMEType = "Unknown / Unsupported";
            string vin = null, hwRef = null, swRef = null, programming_status = null, protocol = null;
            List<string> missing = new List<string>();

            identified = false;
            ClearScreen();
            ShowFaults(null);
            problem = null;

            using (EdiabasNet ediabas = StartEdiabas())
            {
                if (ediabas == null)
                {
                    problem = lastError + "\n\nCheck the cable, the ignition, the COM port, and ecuPath and defaultSGBD in the .config file.";
                }
                else
                {
                    vin = ReadValue(ediabas, "aif_lesen", "AIF_FG_NR", missing);
                    hwRef = ReadValue(ediabas, "hardware_referenz_lesen", "HARDWARE_REFERENZ", missing);
                    if (hwRef == null)
                        problem = "The DME did not send its hardware number (" + lastError + ").\n\nCheck the cable, the ignition and the COM port.";
                    swRef = ReadValue(ediabas, "daten_referenz_lesen", "DATEN_REFERENZ", missing);
                    programming_status = ReadValue(ediabas, "flash_programmier_status_lesen", "FLASH_PROGRAMMIER_STATUS_TEXT", missing);

                    if (!ExecuteJob(ediabas, "DIAGNOSEPROTOKOLL_LESEN", string.Empty))
                        problem = problem ?? "The diagnosis protocol was not read (" + lastError + "). Without it the flasher does not know how to talk to this DME.";
                    else
                        protocol = GetResult_String("DIAG_PROT_IST", ediabas.ResultSets);

                    //Last, so a DME that does not answer this is still identified
                    if (problem == null && (hwRef == "0044560" || hwRef == "0044570") && !ReadVersions(ediabas))
                        missing.Add("program and tune version");
                }
            }

            if (hwRef == "0044560")
                DMEType = "MS45.0";
            if (hwRef == "0044570")
                DMEType = "MS45.1";

            DMEType_Box.Content = DMEType;
            HWRef_Box.Content = hwRef ?? NotRead;
            SWRef_Box.Content = swRef ?? NotRead;
            programStatus_Box.Content = programming_status ?? NotRead;
            VIN_Box.Content = vin ?? NotRead;
            diagProtocol_Box.Content = protocol ?? NotRead;
            ShowVersions();

            if (problem == null && DMEType == "Unknown / Unsupported")
                problem = "Hardware number " + hwRef + " is not an MS45.0 or MS45.1.";
            if (problem != null)
            {
                UpdateButtons();
                return false;
            }

            if (Global.HW_Ref != null && Global.HW_Ref != hwRef && Global.openedFlash != null)
            {
                UnloadFiles();
                missing.Add("(other DME type than before: load the files again)");
            }
            //Flashing relies on these, so only a complete identify changes them
            Global.HW_Ref = hwRef;
            Global.SW_Ref = swRef ?? string.Empty;
            Global.VIN = vin ?? "unknown VIN";
            Global.diagProtocol = protocol;
            identified = true;
            flashFailed = false;
            UpdateButtons();
            if (missing.Count > 0)
                problem = "DME identified. Not read: " + string.Join(", ", missing);
            return true;
        }

        private static string ReadValue(EdiabasNet ediabas, string job, string result, List<string> missing)
        {
            string value = ExecuteJob(ediabas, job, string.Empty) ? GetResult_String(result, ediabas.ResultSets) : string.Empty;
            if (value.Trim().Length > 0)
                return value;
            missing.Add(result);
            return null;
        }

        private static byte[] ReadFile(string name)
        {
            try
            {
                return File.ReadAllBytes(name);
            }
            catch (Exception ex)
            {
                lastError = ex.Message;
                return null;
            }
        }

        private void LoadFile_1(string name)
        {
            bool full = FullBin_CheckBox.IsChecked == true;
            Global.openedFlash = null;
            UpdateButtons();

            byte[] file = ReadFile(name);
            if (file == null)
            {
                Stop("File not loaded", lastError);
                return;
            }

            if (!full)
            {
                if (file.Length < 0x1D000 || file.Length > 0x20000)
                {
                    Status("Invalid tune file length");
                    return;
                }
                if ((dmeProgram == null || !dmeProgram.Valid) && !VerifyParameterMatch(file, Global.SW_Ref) && !AskYesNo("Loaded tune does not match DME's program.\n\nDo you wish to flash anyway?"))
                {
                    Status("File not loaded");
                    return;
                }
            }
            else
            {
                if (file.Length != 0x100000)
                {
                    Status("Invalid flash file length");
                    return;
                }
                if (!VerifyProgramMatch(file, Global.HW_Ref) && !AskYesNo("Loaded program does not match DME hardware.\n\nDo you wish to flash anyway?"))
                {
                    Status("File not loaded");
                    return;
                }
                if (Global.openedMPC != null && !CheckPair(file, Global.openedMPC))
                    return;
            }

            Global.openedFlash = file;
            UpdateButtons();
            Status("Loaded " + Path.GetFileName(name) + "\n" + Describe(file));
        }

        private void LoadFile_2(string name)
        {
            Global.openedMPC = null;
            UpdateButtons();

            byte[] file = ReadFile(name);
            if (file == null)
            {
                Stop("File not loaded", lastError);
                return;
            }
            if (file.Length != 0x70000)
            {
                Status("Invalid mpc file length");
                return;
            }
            if (Global.openedFlash != null && !CheckPair(Global.openedFlash, file))
                return;

            Global.openedMPC = file;
            UpdateButtons();
            Status("Loaded " + Path.GetFileName(name));
        }

        private bool CheckPair(byte[] flash, byte[] mpc)
        {
            if (VerifyFlashMPCMatch(flash, mpc) || AskYesNo("External flash and MPC flash do not match. Flashing anyway may permanently brick your DME.\n\nDo you wish to continue?"))
                return true;
            UnloadFiles();
            Status("Files not loaded");
            return false;
        }

        private bool VerifyParameterMatch(byte[] flash, string swref)
        {
            string binref = System.Text.Encoding.ASCII.GetString(flash.Skip(0x10).Take(0xC).ToArray());

            return !string.IsNullOrEmpty(swref) && swref.Contains(binref);
        }

        private bool VerifyProgramMatch(byte[] flash, string hwref)
        {
            string binref = System.Text.Encoding.ASCII.GetString(flash.Skip(0x6031C).Take(0xC).ToArray());

            return !string.IsNullOrEmpty(hwref) && binref.Contains(hwref);
        }

        private bool VerifyFlashMPCMatch(byte[] flash, byte[] mpc)
        {
            ulong flashnumber, mpcnumber;

            string flashstring = System.Text.Encoding.ASCII.GetString(flash.Skip(0x60310).Take(0xA).ToArray());
            string mpcstring = System.Text.Encoding.ASCII.GetString(mpc.Skip(0x100).Take(0xA).ToArray());

            return ulong.TryParse(flashstring, out flashnumber) && ulong.TryParse(mpcstring, out mpcnumber) && flashnumber - mpcnumber == 500;
        }

        private void UpdateProgressBar(uint progress)
        {
            ProgressDME.Dispatcher.Invoke(() => ProgressDME.Value = progress, System.Windows.Threading.DispatcherPriority.Background);
        }

        private void ProgressDME_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {

        }


        //Read, Write, Erase
        private async void ReadDME() //Could probably simplify this by separating full and partial reads. Might make it easier to add RAM dumping in the future.
        {
            bool full = FullBin_CheckBox.IsChecked == true;
            byte[] MemoryDump = null;
            byte[] mpcdump = null;

            if (!ConfirmCable())
            {
                Status("Nothing read");
                return;
            }
            SetBusy(true, false);
            try
            {
                using (EdiabasNet ediabas = StartEdiabas())
                {
                    if (ediabas == null)
                    {
                        Stop("Read failed", lastError + "\n\nNothing was saved.");
                        return;
                    }
                    if (Global.diagProtocol != "BMW-FAST")
                    {
                        if (!await Task.Run(() => RequestSecurityAccess(ediabas)))
                        {
                            Stop("Security access denied", lastError + "\n\nNothing was read. Ignition off for 30 seconds, then try again.");
                            return;
                        }
                    }

                    Status(full ? "Reading External Flash" : "Reading parameters");
                    await Task.Run(() => MemoryDump = full ? ReadMemory(ediabas, 0x00000, 0xFFFFF, "ROMX") : ReadMemory(ediabas, 0x40000, 0x5CFFF, "ROMX"));

                    if (full && MemoryDump != null)
                    {
                        Status("Reading Internal Flash");
                        await Task.Run(() => mpcdump = ReadMemory(ediabas, 0x00000, 0x6FFFF, "LAR"));
                    }

                    string readError = lastError;
                    bool complete = MemoryDump != null && (!full || mpcdump != null);
                    bool saved = false;
                    if (complete)
                    {
                        Status(null);
                        string name = Global.VIN + "_" + Global.HW_Ref;
                        saved = SaveRead(full ? name + "_Flash" : name, MemoryDump);
                        if (full)
                            saved = SaveRead(name + "_MPC", mpcdump) && saved;
                        dmeTune = TuneInfo.Of(FlashImages.TuneOf(MemoryDump));
                        if (full)
                            dmeProgram = ProgramInfo.Of(MemoryDump);
                        ShowVersions();
                    }

                    bool back = true;
                    if (Global.diagProtocol != "BMW-FAST")
                        back = ExecuteJob(ediabas, "diagnose_mode", "DEFAULT;PC9600") && ExecuteJob(ediabas, "SET_PARAMETER", ";9600");

                    if (!complete)
                        Stop("Read failed", readError + "\n\nNothing was saved, because the read is not complete. The DME was not changed.\nIgnition off for 30 seconds, then try again.");
                    else if (!back)
                        Stop(saved ? "Read saved, DME not switched back" : "Not saved", "The DME did not go back to normal diagnosis (" + lastError + "). Ignition off for 30 seconds.");
                    else
                        Status(saved ? "Read complete and saved" : "Not saved");
                }
            }
            catch (Exception ex)
            {
                Stop("Read failed", ex.Message + "\n\nThe DME was not changed.");
            }
            finally
            {
                SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);
                SetBusy(false, false);
            }
        }

        private bool SaveRead(string name, byte[] data)
        {
            try
            {
                string file = AskSaveName(name);
                if (file == null)
                    return false;
                File.WriteAllBytes(file, data);
                return true;
            }
            catch (Exception ex)
            {
                Warn("Error trying to save file: " + ex.Message);
                return false;
            }
        }

        private byte[] ReadMemory(EdiabasNet ediabas, uint start, uint end, string MemSegment)
        {
            SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS | EXECUTION_STATE.ES_SYSTEM_REQUIRED | EXECUTION_STATE.ES_AWAYMODE_REQUIRED);

            byte[] MemoryDump = new byte[end - start + 1];
            uint length = end - start + 1;
            uint lengthRemaining = length;
            uint segLength = 254;
            uint bytesRead = 0;

            while (bytesRead < length)
            {
                if (lengthRemaining < segLength)
                    segLength = lengthRemaining;
                byte[] MemoryRead = ExecuteJob(ediabas, "speicher_lesen_ascii", MemSegment + ";" + start + ";" + segLength) ? GetResult_ByteArray("DATEN", ediabas.ResultSets) : null;
                if (MemoryRead == null || MemoryRead.Length != segLength)
                {
                    if (MemoryRead != null)
                        lastError = "the DME sent " + MemoryRead.Length + " bytes instead of " + segLength;
                    lastError = "Stopped at " + MemSegment + " 0x" + start.ToString("X") + ": " + lastError;
                    SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);
                    return null;
                }

                Buffer.BlockCopy(MemoryRead, 0, MemoryDump, (int)bytesRead, MemoryRead.Length);
                bytesRead += segLength;

                start = start + segLength;
                lengthRemaining = lengthRemaining - segLength;

                uint progress = bytesRead * 100 / length;
                UpdateProgressBar(progress);


            }
            SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);
            return MemoryDump;
        }

        private static bool ConfirmCable()
        {
            const int Most = 1;
            int latency = CableLatency(Global.Port);
            return latency <= Most || AskYesNo("The latency timer of the cable on " + Global.Port + " is " + latency + " ms. It has to be 1 ms, otherwise the transfer breaks off. After an erase the engine would not start.\n\n" +
                "Windows Device Manager > Ports > " + Global.Port + " > Properties > Port Settings > Advanced > Latency Timer: 1. Then unplug the cable and plug it in again.\n\nContinue anyway?");
        }

        private bool ConfirmNotIdentified()
        {
            return identified || AskYesNo("The DME is not identified. The last good identify was " + Global.HW_Ref + ", " + Global.VIN + ".\n\nOnly continue if this is still the same DME. Flash anyway?");
        }

        private bool ConfirmTunePair(byte[] file, TuneInfo tune)
        {
            string why;
            if (file.Length == FlashImages.FullLength && Pair.Check(ProgramInfo.Of(file), tune, out why) == Fit.Wrong)
                return AskYesNo("This file is mixed. " + why + "\n\nFlash this tune anyway?");
            Fit fit = Pair.Check(dmeProgram, tune, out why);
            if (fit == Fit.Wrong)
                return AskYesNo("This tune does not fit the program in the DME.\n\n" + why + "\n\nFlash the matching program too. Flash the tune now?");
            if (fit == Fit.Unknown && dmeProgram != null && dmeProgram.Valid)
                return AskYesNo(why + "\n\nOnly continue if you know that this tune is made for it. Flash the tune now?");
            if (fit == Fit.Unknown)
                return AskYesNo("The flasher does not know which program is in the DME. This tune is " + (tune.Number == 0 ? "for BMW's program " + tune.Reference.Substring(0, Math.Min(10, tune.Reference.Length)) + ".." : "for " + tune) +
                                ". With another program the engine may not start or get the wrong fuel.\n\nIs the right program in this DME? If you are not sure: No, then Identify DME, or Flash Program first.");
            return true;
        }

        private bool ConfirmProgramPair(byte[] file)
        {
            string why;
            ProgramInfo program = ProgramInfo.Of(file);
            if (Pair.Check(program, TuneInfo.Of(FlashImages.TuneOf(file)), out why) == Fit.Wrong)
                return AskYesNo("This file is mixed. " + why + "\n\nFlash this program anyway?");
            Fit fit = Pair.Check(program, dmeTune, out why);
            if (fit == Fit.Good)
                return true;
            return AskYesNo("Program to flash: " + program + ".\n\n" + (fit == Fit.Wrong ? "The tune that is in the DME now does not fit it. " : "The flasher can not tell if the tune in the DME fits it. ") + why +
                            "\n\nAfter this, press Flash Tune with the same file. Do not start the engine before both are done.\n\nFlash the program now?");
        }

        //Reads the program and tune version, no login needed. Returns false if something could not be read.
        private bool ReadVersions(EdiabasNet ediabas)
        {
            byte[] sum = ReadBytes(ediabas, Marks.ProgramSum, 4), reference = sum == null ? null : ReadBytes(ediabas, Marks.ProgramRef, 12);
            byte[] name = reference == null ? null : ReadBytes(ediabas, Marks.Name, Marks.NameLength), check = name == null ? null : ReadBytes(ediabas, Marks.TuneCheck, 8);
            byte[] tuneRef = check == null ? null : ReadBytes(ediabas, Marks.TuneRef, 12), mark = tuneRef == null ? null : ReadBytes(ediabas, Marks.TuneMark, 8);
            dmeProgram = check == null ? null : new ProgramInfo(sum, reference, name, check);
            dmeTune = mark == null ? null : new TuneInfo(tuneRef, mark);
            return mark != null;
        }

        private static byte[] ReadBytes(EdiabasNet ediabas, int at, int length)
        {
            byte[] data = ExecuteJob(ediabas, "speicher_lesen_ascii", "ROMX;" + at + ";" + length) ? GetResult_ByteArray("DATEN", ediabas.ResultSets) : null;
            return data != null && data.Length == length ? data : null;
        }

        private void ShowVersions()
        {
            string why;
            Fit fit = Pair.Check(dmeProgram, dmeTune, out why);
            Program_Box.Content = dmeProgram == null ? "not read" : dmeProgram.Valid ? dmeProgram.ToString() : "no valid program";
            Tune_Box.Content = (dmeTune == null ? "not read" : dmeTune.Valid ? dmeTune.ToString() : "no valid tune") + (fit == Fit.Good ? " - fits the program" : fit == Fit.Wrong ? " - DOES NOT FIT THE PROGRAM" : "");
            Tune_Box.Foreground = fit == Fit.Wrong ? System.Windows.Media.Brushes.Red : System.Windows.Media.Brushes.Black;
            Tune_Box.ToolTip = why;
        }

        private string Describe(byte[] file)
        {
            bool full = file.Length == FlashImages.FullLength;
            string why;
            TuneInfo tune = TuneInfo.Of(FlashImages.TuneOf(file));
            ProgramInfo program = full ? ProgramInfo.Of(file) : dmeProgram;
            Fit fit = Pair.Check(program, tune, out why);
            string text = (full ? "Program " + program + ", tune " : "Tune ") + tune;
            if (fit == Fit.Wrong)
                return text + (full ? ". WARNING: this file is mixed, they do not fit together." : ". WARNING: it does not fit the program in the DME (" + program + ").");
            return text;
        }

        private async void FlashDME_Data()
        {
            byte[] file = Global.openedFlash;
            byte[] toFlash = null;
            MonitorState monitor;
            string reason;

            //Prepare everything first. An error after the erase would leave the DME without a tune.
            try
            {
                toFlash = FlashImages.PrepareTune(file, out monitor, out reason);
            }
            catch (Exception ex)
            {
                Stop("Tune not flashed", ex.Message + "\n\nThe DME was not contacted.");
                return;
            }
            TuneInfo tune = TuneInfo.Of(toFlash);

            if (!ConfirmCable() || !ConfirmNotIdentified() || !ConfirmTunePair(file, tune) ||
                (monitor == MonitorState.NotCorrected && !AskYesNo("The checksum of the safety monitor was not corrected.\n" + reason + "\n\nThis is fine if you did not change any monitor table. If you did, the throttle will stay closed.\n\nFlash anyway?")))
            {
                Status("Tune not flashed");
                return;
            }

            string done = monitor == MonitorState.Corrected ? "Tune flash successful. Monitor checksum corrected." : "Tune flash successful";
            bool success = await FlashParts("Flash Tune", "Daten", 0x2040000, 0x20000, done, true,
                new FlashPart("Flashing ECU", toFlash, 0x2040000, 0x205CFFF));
            if (success)
            {
                string why;
                dmeTune = tune;
                ShowVersions();
                tuneMissing = tuneMissing && Pair.Check(dmeProgram, dmeTune, out why) != Fit.Good;
            }
            else if (flashFailed)
                dmeTune = null;
        }

        private async void Flashfull()
        {
            byte[] file = Global.openedFlash, mpc = Global.openedMPC;
            byte[] external = null;
            bool monitorRight = true;

            try
            {
                external = FlashImages.PrepareProgram(file, mpc);
                monitorRight = MonitorChecksum.ProgramSumRight(file, mpc);
            }
            catch (Exception ex)
            {
                Stop("Program not flashed", ex.Message + "\n\nThe DME was not contacted.");
                return;
            }

            if (!ConfirmCable() || !ConfirmNotIdentified() || !ConfirmProgramPair(file) ||
                (!monitorRight && !AskYesNo("The safety monitor's checksum over the program is wrong. The flasher does not correct this one: it means that monitor code was changed.\n\nThe throttle will probably stay closed. Flash anyway?")))
            {
                Status("Program not flashed");
                return;
            }

            string unfit;
            ProgramInfo program = ProgramInfo.Of(file);
            Fit fit = Pair.Check(program, dmeTune, out unfit);
            string done = fit != Fit.Good ? "Program flash successful. NOW press Flash Tune with the same file." : "Program flash successful. The tune was not changed.";
            bool success = await FlashParts("Flash Program", "Programm", 0x2060000, 0xA0000, done, false,
                new FlashPart("Flashing External Program", external, 0x2060000, 0x20FFF3F),
                new FlashPart("Flashing Internal Program", mpc.ToArray(), 0, 0x6FFFF));
            if (success)
            {
                dmeProgram = program;
                ShowVersions();
                tuneMissing = fit != Fit.Good;
            }
            else if (flashFailed)
                dmeProgram = null;
        }

        private class FlashPart
        {
            public readonly string Text;
            public readonly byte[] Data;
            public readonly uint Start, End;
            public FlashPart(string text, byte[] data, uint start, uint end) { Text = text; Data = data; Start = start; End = end; }
        }

        //Login, erase, write, signature check, reset. Stops at the first step that fails.
        private async Task<bool> FlashParts(string button, string signatureArea, uint eraseStart, uint eraseBlock, string done, bool isTune, params FlashPart[] parts)
        {
            bool eraseSent = false;
            string failed = null;
            string warning = null;  //flashed, but something after it went wrong
            bool success = false;

            foreach (FlashPart part in parts)
                if (part.Data.Length < part.End - part.Start + 1)
                {
                    Stop(button + " not started", "Internal error: wrong data length. The DME was not contacted.");
                    return false;
                }

            SetBusy(true, true);
            try
            {
                using (EdiabasNet ediabas = StartEdiabas())
                {
                    if (ediabas == null)
                        failed = "Connection";
                    else if (!await Task.Run(() => RequestSecurityAccess(ediabas)))
                        failed = "Security access";
                    else if (Global.diagProtocol == "BMW-FAST" &&
                             !(ExecuteJob(ediabas, "normaler_datenverkehr", "nein;nein;ja") && ExecuteJob(ediabas, "normaler_datenverkehr", "ja;nein;nein")))
                        failed = "Stopping the CAN traffic";

                    if (failed == null)
                    {
                        Status("Erasing Flash");
                        eraseSent = true;
                        if (!await Task.Run(() => EraseECU(ediabas, eraseBlock, eraseStart)))
                            failed = "Erase";
                    }

                    foreach (FlashPart part in parts)
                    {
                        if (failed != null)
                            break;
                        Status(part.Text);
                        if (!await Task.Run(() => FlashAreas(ediabas, part)))
                            failed = part.Text;
                    }

                    if (failed == null)
                        await Task.Run(() => failed = FinishFlash(ediabas, signatureArea, isTune, out warning));

                    success = failed == null;
                    if (success)
                    {
                        Status(done);
                        string problem;
                        flashFailed = !IdentDME(out problem);
                        if (flashFailed)
                            warning = (warning == null ? "" : warning + "\n\n") + "The DME did not answer completely after the flash: " + problem;
                        else if (problem != null)
                            Status(done + "\n" + problem);
                    }
                }
            }
            catch (Exception ex)
            {
                success = false;
                failed = failed ?? "Unexpected error";
                lastError = ex.Message;
            }
            finally
            {
                SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);
                if (!success)
                {
                    identified = false;
                    flashFailed = true;
                    ClearScreen();
                }
                SetBusy(false, false);
            }

            if (!success)
                Stop(button + " FAILED", "Step: " + failed + "\nReason: " + lastError + "\n\n" + (eraseSent
                    ? (isTune ? "The tune" : "The program") + " in the DME is erased, incomplete or not accepted. The engine will not start.\n" + FlashModeHelp
                    : "Nothing was erased. The DME still has its old program and tune.\nIgnition off for 30 seconds, click Identify DME and try again."));
            else if (warning != null)
                Warn(done + "\n\n" + warning + "\n\nIgnition off for 30 seconds, on again, then click Identify DME.");
            return success;
        }

        private string FinishFlash(EdiabasNet ediabas, string signatureArea, bool isTune, out string warning)
        {
            warning = null;
            if (Global.diagProtocol != "BMW-FAST")
            {
                if (!ExecuteJob(ediabas, "diagnose_mode", "DEFAULT;PC9600"))
                    return "Back to normal diagnosis";
                if (!ExecuteJob(ediabas, "SET_PARAMETER", ";9600"))
                    return "Back to normal speed";
            }
            else
            {
                if (isTune && !ExecuteJob(ediabas, "diagnose_mode", "DEFAULT"))
                    return "Back to normal diagnosis";
                if (!ExecuteJob(ediabas, "normaler_datenverkehr", "ja;nein;ja"))
                    return "Restarting the CAN traffic";
            }

            if (!ExecuteJob(ediabas, "FLASH_PROGRAMMIER_STATUS_LESEN", String.Empty))
                return "Reading the flash status before the signature check";

            Status("Checking signature");
            if (!ExecuteJob(ediabas, "FLASH_SIGNATUR_PRUEFEN", signatureArea + ";64"))
            {
                string error = lastError;
                bool reset = ExecuteJob(ediabas, "STEUERGERAETE_RESET", String.Empty);
                lastError = error + (reset ? "" : " (the DME did not confirm the reset either)");
                return "Signature check";
            }
            if (!ExecuteJob(ediabas, "FLASH_PROGRAMMIER_STATUS_LESEN", String.Empty))
                return "Reading the flash status after the signature check";

            Status("Resetting ECU");
            if (!ExecuteJob(ediabas, "STEUERGERAETE_RESET", String.Empty))
                warning = "The signature is good, but the DME did not confirm the reset (" + lastError + ").";
            return null;
        }

        //Fast Write leaves out empty (FF) areas, the erase already made them empty.
        //Every area is a download of its own, and starts and ends on a 64 byte page of the internal flash.
        private bool FlashAreas(EdiabasNet ediabas, FlashPart part)
        {
            const uint Page = 64, Worth = 1024;     //a smaller gap takes less time than a new download
            uint start = part.Start, at = part.Start, end = part.End + 1;

            while (Global.FastWrite && Global.diagProtocol != "BMW-FAST" && at < end)
            {
                uint filled = at;
                while (filled < end && part.Data[filled - part.Start] == 0xFF)
                    ++filled;
                uint gapStart = (at + Page - 1) / Page * Page, gapEnd = filled == end ? end : filled / Page * Page;
                if (gapEnd >= gapStart + Worth)
                {
                    if (gapStart > start && !FlashBlock(ediabas, part.Data, start, gapStart - 1, part.Start, part.End))
                        return false;
                    start = gapEnd;
                }
                at = filled + 1;
            }
            return start >= end || FlashBlock(ediabas, part.Data, start, end - 1, part.Start, part.End);
        }

        private static byte[] FlashTelegram(byte[] header, byte[] data, int at, int length)
        {
            byte[] telegram = new byte[header.Length + length + 1];
            header.CopyTo(telegram, 0);
            Buffer.BlockCopy(data, at, telegram, header.Length, length);
            telegram[telegram.Length - 1] = 3;
            return telegram;
        }

        private bool FlashBlock(EdiabasNet ediabas, byte[] toFlash, uint blockStart, uint blockEnd, uint dataStart, uint dataEnd)
        {
            SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS | EXECUTION_STATE.ES_SYSTEM_REQUIRED | EXECUTION_STATE.ES_AWAYMODE_REQUIRED); //Should prevent system from going idle while flashing

            uint blockLength = blockEnd - blockStart + 1;

            byte[] flashAddressSet = new Byte[22];
            flashAddressSet[0] = 1;
            flashAddressSet[21] = 3;

            BitConverter.GetBytes(blockStart).CopyTo(flashAddressSet, 17);
            BitConverter.GetBytes(blockLength).CopyTo(flashAddressSet, 13);
            //See ediabas comments on flash_schreiben_adresse to see details on how this array should be set


            byte[] flashHeader = new Byte[21];
            int flashSegLength = 0xFD;
            flashHeader[0] = 1;
            flashHeader[13] = (byte)flashSegLength;

            string flashAddressJob = "flash_schreiben_adresse";
            string flashJob = "flash_schreiben";
            string flashEndJob = "flash_schreiben_ende";
            
            if (!ExecuteJob(ediabas, flashAddressJob, flashAddressSet))
            {
                lastError = "Failed to set flash address: " + lastError;
                SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);
                return false;
            }

            while (blockLength > 0)
            {
                if (blockLength < flashSegLength)
                {
                    flashSegLength = (int)blockLength;
                    flashHeader[13] = (byte)flashSegLength;
                }
                BitConverter.GetBytes(blockStart).CopyTo(flashHeader, 17);

                if (!ExecuteJob(ediabas, flashJob, FlashTelegram(flashHeader, toFlash, (int)(blockStart - dataStart), flashSegLength))
                    || !ResultNotBad(ediabas, "FLASH_SCHREIBEN_STATUS", "the DME reports that the block was not written")) //See Ediabas comments for details on what the flash message should look like
                {
                    string error = "Flash failed at 0x" + blockStart.ToString("X") + ": " + lastError;
                    Status("Flash failed. Resetting DME.");
                    bool reset = ExecuteJob(ediabas, "STEUERGERAETE_RESET", String.Empty);
                    lastError = error + (reset ? "" : " (the DME did not confirm the reset either)");
                    SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);
                    return false;
                }
                blockStart += (uint)flashSegLength;
                blockLength -= (uint)flashSegLength;

                uint progress = (blockStart - dataStart) * 100 / (dataEnd - dataStart);
                UpdateProgressBar(progress);

            }
            if (!ExecuteJob(ediabas, flashEndJob, flashAddressSet))
            {
                lastError = "Failed to end flash job: " + lastError;
                SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);
                return false;
            }
            SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS); //Allow system to idle
            return true;
        }

        private bool EraseECU(EdiabasNet ediabas, uint blockLength, uint blockStart)
        {
            string flashEraseJob = "flash_loeschen";

            //byte[] eraseCommand = { 01, 01, 00, 00, 0xFE, 00, 00, 00, 00, 0xFF, 00, 00, 00, 0x44, 0xEA, 01, 00, 00, 00, 0x84, 00, 03 };
            byte[] eraseCommand = new Byte[22];
            eraseCommand[0] = 1;
            eraseCommand[4] = 0xFE;

            BitConverter.GetBytes(blockStart).CopyTo(eraseCommand, 17); //Start address
            BitConverter.GetBytes(blockLength).CopyTo(eraseCommand, 13); //Length - doesn't really matter for erases. 
                                                                         //Erasing something in the program space will erase the entire program space, erasing anything in the parameter space will erase entire parameter space)
            return ExecuteJob(ediabas, flashEraseJob, eraseCommand)
                && ResultNotBad(ediabas, "FLASH_LOESCHEN_STATUS", "the DME reports that the flash was not erased");
        }

        //If an erase or write fails, JOB_STATUS still says OKAY. The DME reports it as status 2 (71 02 02 or 76 xx xx 02).
        private static bool ResultNotBad(EdiabasNet ediabas, string resultName, string text)
        {
            foreach (Dictionary<string, EdiabasNet.ResultData> dictionary in ediabas.ResultSets)
                foreach (EdiabasNet.ResultData resultData in dictionary.Values)
                    if (resultData.Name == resultName && resultData.OpData is long && ((long)resultData.OpData == 2 || (long)resultData.OpData == 5))
                    {
                        lastError = text + " (status " + resultData.OpData + ")";
                        return false;
                    }
            return true;
        }


        //Security Access
        private bool RequestSecurityAccess(EdiabasNet ediabas)
        {
            Checksums_Signatures ChecksumsSignatures = new Checksums_Signatures();

            this.Dispatcher.Invoke(() =>
            {
                statusTextBlock.Text = "Requesting Security Access";
            });
            if (!ExecuteJob(ediabas, "seriennummer_lesen", string.Empty))
                return false;
            byte[] serialReply = GetResult_ByteArray("_TEL_ANTWORT", ediabas.ResultSets);
            if (serialReply == null || serialReply.Length < 5)
            {
                lastError = "the serial number of the DME was not read";
                return false;
            }
            byte[] serialNumber = serialReply.Skip(serialReply.Length - 5).Take(4).ToArray(); //DME uses last 4 bytes of serial number in authentication message
            byte[] userID = new byte[4]; //user ID can be any 4 bytes. 
            Random rng = new Random();
            byte[] message = null;
            for (int i = 0; i < 20 && message == null; ++i)
            {
                rng.NextBytes(userID); //Probably a bit wasteful to use a random number generator over pulling 4 bytes out of my ass, but whatever.
                if (!ExecuteJob(ediabas, "authentisierung_zufallszahl_lesen", "3;0x" + BitConverter.ToUInt32(userID.Reverse().ToArray(), 0).ToString("X")))//Request random number, passing the "userID" generated above as an argument
                    return false;
                byte[] seed = GetResult_ByteArray("ZUFALLSZAHL", ediabas.ResultSets); //DME sends a random number

                try
                {
                    message = ChecksumsSignatures.GetSecurityAccessMessage(userID, serialNumber, seed);
                    //The DME refuses small signatures even when they are right: it takes too long to calculate them. Byte 85 is the highest one.
                    if (message[85] < 16)
                        message = null;
                }
                catch (Exception) { } //an answer with leading zeros cannot be sent
            }
            if (message == null)
            {
                lastError = "no usable random number from the DME, just try again";
                return false;
            }

            if (!ExecuteJob(ediabas, "authentisierung_start", message)) //Sign message using level 3 private key. If DME decrypts successfully and it matches its own calculation, security access is granted
                return false;

            if (Global.diagProtocol != "BMW-FAST") //If not using the BMW-FAST protocol (BN2000 cars, i.e E60/E65 MS45), raise baudrate (from 9600 default) to 115200
            {                                      //Could add an option to lower baudrate for scenarios where it doesn't work. 
                                                   //On the other hand, probably shouldn't encourage flashing with an unstable connection

                if (!ExecuteJob(ediabas, "diagnose_mode", "ECUPM;PC115200")) //Request ECUProgramming mode @ baudrate 115200
                {
                    return false;
                }
                if (!ExecuteJob(ediabas, "SET_PARAMETER", ";115200")) //Sets serial port baudrate to 115200
                {
                    return false;
                }
                if (!ExecuteJob(ediabas, "ACCESS_TIMING_PARAMETER", "00;120;24;240;00")) //WinKFP does this -- not 100% sure of what it actually changes. If job is skipped, communications don't work
                                                                                         //If not set to what the specific module wants, the job doesn't execute. 
                {
                    return false;
                }

                if (!ExecuteJob(ediabas, "SET_PARAMETER", ";115200;;" + (Global.FastWrite ? "13" : "15")))
                {
                    return false;
                }

            }

            else //"BMW-FAST" cars communicate @ 115200 natively and don't need all those parameters set
            {
                if (!ExecuteJob(ediabas, "diagnose_mode", "ECUPM"))
                {
                    return false;
                }
            }
            return true;//Should be in ECU Programming Mode now

        }


        //The below is basically ripped straight out of example ediabaslib code
        private EdiabasNet StartEdiabas()
        {
            EdiabasNet ediabas = new EdiabasNet();
            EdInterfaceBase edInterface;
            edInterface = new EdInterfaceObd();


            ediabas.EdInterfaceClass = edInterface;
            ediabas.ProgressJobFunc = ProgressJobFunc;
            ediabas.ErrorRaisedFunc = ErrorRaisedFunc;

            ((EdInterfaceObd)edInterface).ComPort = Global.Port;

            ediabas.ArgBinary = null;
            ediabas.ArgBinaryStd = null;
            ediabas.ResultsRequests = string.Empty;

            ediabas.SetConfigProperty("EcuPath", Global.ecuPath);
            ediabas.ResultsRequests = string.Empty;

            try
            {
                ediabas.ResolveSgbdFile(Global.sgbd);
            }

            catch (Exception ex2)
            {
                System.Diagnostics.Debug.WriteLine("ResolveSgbdFile failed: " + EdiabasNet.GetExceptionText(ex2));
                lastError = "No connection to the DME, or " + Global.sgbd + " was not found in " + Global.ecuPath + " (" + ErrorText(ediabas, ex2) + ")";
                ediabas.Dispose();
                return null;
            }

            return ediabas;
        }

        private static void ProgressJobFunc(EdiabasNet ediabas)
        {
            string infoProgressText = ediabas.InfoProgressText;
            int infoProgressPercent = ediabas.InfoProgressPercent;
            string text = string.Empty;
            if (infoProgressPercent >= 0)
            {
                text += string.Format("{0,3}% ", infoProgressPercent);
            }
            if (infoProgressText.Length > 0)
            {
                text += string.Format("'{0}'", infoProgressText);
            }
            if (text.Length > 0)
            {
                System.Diagnostics.Debug.WriteLine("Progress: " + text);
            }
        }

        private static void ErrorRaisedFunc(EdiabasNet.ErrorCodes error)
        {
            string errorDescription = EdiabasNet.GetErrorDescription(error);
            System.Diagnostics.Debug.WriteLine("Error occured: 0x{0:X08} {1}", new object[]
            {
        (uint)error,
        errorDescription
            });
        }

        private static string GetResult_String(string resultName, List<Dictionary<string, EdiabasNet.ResultData>> resultSets)
        {
            string result = string.Empty;
            if (resultSets != null)
            {
                foreach (Dictionary<string, EdiabasNet.ResultData> dictionary in resultSets)
                {
                    foreach (string key in from x in dictionary.Keys
                                           orderby x
                                           select x)
                    {
                        EdiabasNet.ResultData resultData = dictionary[key];
                        if (resultData.Name == resultName && resultData.OpData is string)
                            result = (string)resultData.OpData;
                    }
                }
            }
            return result;
        }

        private static byte[] GetResult_ByteArray(string resultName, List<Dictionary<string, EdiabasNet.ResultData>> resultSets)
        {
            byte[] result = null;
            if (resultSets != null)
            {
                foreach (Dictionary<string, EdiabasNet.ResultData> dictionary in resultSets)
                {
                    foreach (string key in from x in dictionary.Keys
                                           orderby x
                                           select x)
                    {
                        EdiabasNet.ResultData resultData = dictionary[key];
                        if (resultData.Name == resultName && resultData.OpData is byte[])
                            result = (byte[])resultData.OpData;

                    }
                }
            }
            return result;
        }

        private static volatile string lastError = string.Empty;

        private static string ErrorText(EdiabasNet ediabas, Exception ex)
        {
            return ediabas.ErrorCodeLast != EdiabasNet.ErrorCodes.EDIABAS_ERR_NONE ? EdiabasNet.GetErrorDescription(ediabas.ErrorCodeLast) : ex.Message;
        }

        private static bool JobOkay(EdiabasNet ediabas, string Job)
        {
            string status = GetResult_String("JOB_STATUS", ediabas.ResultSets);
            if (status == "OKAY")
                return true;
            lastError = Job.ToLower() + ": " + (status.Length > 0 ? status : "no answer");
            return false;
        }

        private static bool ExecuteJob(EdiabasNet ediabas, string Job, string Arg)
        {
            ediabas.ArgString = Arg;
            try
            {
                ediabas.ExecuteJob(Job);
            }
            catch (Exception ex)
            {
                if (ediabas.ErrorCodeLast == EdiabasNet.ErrorCodes.EDIABAS_ERR_NONE)
                {
                    System.Diagnostics.Debug.WriteLine("Job execution failed: " + EdiabasNet.GetExceptionText(ex));
                    System.Diagnostics.Debug.WriteLine("");

                }
                lastError = Job.ToLower() + ": " + ErrorText(ediabas, ex);
                return false;
            }
            return JobOkay(ediabas, Job);
        }

        private static bool ExecuteJob(EdiabasNet ediabas, string Job, byte[] Arg)
        {
            ediabas.ArgBinary = Arg;
            try
            {
                ediabas.ExecuteJob(Job);
            }
            catch (Exception ex)
            {
                if (ediabas.ErrorCodeLast == EdiabasNet.ErrorCodes.EDIABAS_ERR_NONE)
                {
                    System.Diagnostics.Debug.WriteLine("Job execution failed: " + EdiabasNet.GetExceptionText(ex));
                    System.Diagnostics.Debug.WriteLine("");
                }
                lastError = Job.ToLower() + ": " + ErrorText(ediabas, ex);
                return false;
            }
            return JobOkay(ediabas, Job);
        }
    }
}
