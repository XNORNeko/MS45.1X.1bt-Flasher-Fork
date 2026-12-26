using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace MS45_Flasher
{
    public enum Fit { Good, Unknown, Wrong }

    //Addresses in a full read (ROMX), a tune file starts at 0x40000.
    //New versions of MS45.1X.1bt have to keep these places.
    public static class Marks
    {
        public const string Project = "MS45.1X.1bt";   //up to 0.11.0 the program only says MS45.1X
        public const int Tune = 0x40000;
        public const int ProgramSum = 0x60000, ProgramRef = 0x6031C, Name = 0xDC860, TuneCheck = 0xDD00C;
        public const int TuneRef = Tune + 0x10, TuneMark = Tune + 0x15490;
        public const int NameLength = 48;              //32 bytes of text, then the start of the recovery gate
        public const uint StockSum = 0x072EABB4;       //checksum of BMW's 0044570LO02S
    }

    public class ProgramInfo
    {
        public string Reference;    //e.g. 0044570LO02S
        public string Name;
        public string Revision;
        public bool Ours;
        public bool OtherX;         //somebody else's MS45.1X
        public bool Changed;
        public string Label = "";
        public int? Wants;          //tune number it needs, 0 = a tune without number, null = unknown

        public ProgramInfo(byte[] sum, byte[] reference, byte[] name, byte[] check)
        {
            Reference = FlashImages.Text(reference, 0, 12);
            Name = Reference.StartsWith("0044560") ? "MS45.0" : "MS45.1";
            Revision = "";
            Wants = 0;
            if (!Reference.StartsWith("0044570"))
                return;

            string text = new string(name.Take(32).TakeWhile(c => c >= 32 && c < 127).Select(c => (char)c).ToArray()).Trim();
            Match m = Regex.Match(text, @"^MS45\.?1X(\S*)\s*(.*)$");
            if (m.Success)
            {
                bool gate = FlashImages.Be32(name, 32) == 0x3D600040 && FlashImages.Be32(name, 36) >> 16 == 0x396B;
                Ours = m.Groups[1].Value == ".1bt" || (m.Groups[1].Value == "" && gate);
                OtherX = !Ours;
                Name = Ours ? Marks.Project : "MS45.1X" + m.Groups[1].Value;
                Revision = m.Groups[2].Value;

                //The tune number is part of the program code: lis r10,'MS' + ori r10,r10,number
                uint first = FlashImages.Be32(check, 0), second = FlashImages.Be32(check, 4);
                if (first == 0x3D404D53 && second >> 16 == 0x614A)
                    Wants = (int)(second & 0xFFFF);
                else if (!Ours || first != 0xFFFFFFFF)
                    Wants = null;
            }
            else if (Reference == "0044570LO02S" && FlashImages.Be32(sum, 0) != Marks.StockSum)
            {
                Changed = true;
                Label = text.Length >= 4 && text.All(c => char.IsLetterOrDigit(c) || " .+-_".IndexOf(c) >= 0) ? text : "";
            }
        }

        public static ProgramInfo Of(byte[] full)
        {
            return new ProgramInfo(Cut(full, Marks.ProgramSum, 4), Cut(full, Marks.ProgramRef, 12), Cut(full, Marks.Name, Marks.NameLength), Cut(full, Marks.TuneCheck, 8));
        }

        static byte[] Cut(byte[] data, int at, int length) { return data.Skip(at).Take(length).ToArray(); }

        public bool IsX { get { return Ours || OtherX; } }

        public bool Valid { get { return Regex.IsMatch(Reference, "^00445[67]0[A-Z]{2}[0-9]{2}S$"); } }

        public string Title { get { return (Name + " " + Revision).Trim(); } }

        public override string ToString()
        {
            return OtherX ? Title + " (another project)" : Changed ? Name + ", changed program" + (Label == "" ? "" : ": " + Label) : Title;
        }
    }

    public class TuneInfo
    {
        public string Reference;
        public int Number;          //0 = no MS45.1X.1bt tune

        public TuneInfo(byte[] reference, byte[] mark)
        {
            Reference = FlashImages.Text(reference, 0, 12);
            uint first = FlashImages.Be32(mark, 0);
            if (first >> 16 == 0x4D53 && FlashImages.Be32(mark, 4) == ~first)
                Number = (int)(first & 0xFFFF);
        }

        public static TuneInfo Of(byte[] tune)
        {
            const int mark = Marks.TuneMark - Marks.Tune;
            return new TuneInfo(tune.Skip(0x10).Take(12).ToArray(), tune.Skip(mark).Take(8).ToArray());
        }

        public static string RevisionOf(int number)
        {
            switch (number)
            {
                case 2: return "0.2.0";
                case 3: return "0.3.0";
                case 4: return "0.4.0";
                case 5: return "0.5.0";
                case 6: return "0.6.0 / 0.6.1";
                case 7: case 8: return "0.7.0 test build";
                case 9: return "0.7.0";
                case 10: return "0.8.0";
                case 11: return "0.9.0";
                case 12: return "0.10.0";
                case 13: return "0.11.0 / 0.11.1";
                default: return "tune number " + number;
            }
        }

        public bool Valid { get { return Regex.IsMatch(Reference, "^00445[67]0[A-Z]{2}[0-9]{2}S$"); } }

        public override string ToString()
        {
            return Number == 0 ? "BMW layout" : Marks.Project + " " + RevisionOf(Number);
        }
    }

    public static class Pair
    {
        //why = the reason and what it causes, shown to the user
        public static Fit Check(ProgramInfo program, TuneInfo tune, out string why)
        {
            why = null;
            if (program == null || tune == null || !program.Valid || !tune.Valid)
            {
                why = "The version of the " + (program == null || !program.Valid ? "program" : "tune") + " is not known.";
                return Fit.Unknown;
            }
            //Program and tune of one BMW version share the first ten characters, e.g. 0044570LO0
            if (program.Reference.Substring(0, 10) != tune.Reference.Substring(0, 10))
            {
                why = "The tune is for another BMW program version (tune " + tune.Reference + ", program " + program.Reference + "). The engine may not start or run wrong.";
                return Fit.Wrong;
            }
            if (program.Wants == tune.Number)
                return Fit.Good;
            if (program.Wants == null && tune.Number == 0)
            {
                why = "The program is " + program + ". The flasher can not check which tune it needs.";
                return Fit.Unknown;
            }
            why = "The program is " + program + ", but the tune is " + (tune.Number == 0 ? "not made for it (it has BMW's layout)" : "for " + tune) + ". ";
            if (program.Wants == null)
                why += "Do not start the engine with this.";
            else if (program.Wants == 0)
                why += "The engine would get about half the fuel, and the DME can not notice it. Do not start the engine.";
            else
                why += "The engine will not start: the injectors stay off.";
            return Fit.Wrong;
        }
    }
}
