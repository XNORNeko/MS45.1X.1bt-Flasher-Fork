using System;
using System.IO;
using System.Linq;
using System.Text;

namespace MS45_Flasher
{
    public enum MonitorState { AlreadyRight, Corrected, NotCorrected }

    //Checksum of the safety monitor: 64 bit sum over tune 0x240-0x7C7, stored at 0x57DC. If it is wrong, the throttle stays closed.
    //Only known for program 0044570LO02S and its tunes 0044570LO00S, other versions are not changed.
    public static class MonitorChecksum
    {
        public const string TuneReference = "0044570LO00S";
        public const string ProgramReference = "0044570LO02S";
        const int CalStart = 0x240, CalEnd = 0x7C8, CalStored = 0x57DC;
        const ulong Seed = 0x0123456789ABCDEF;

        static ulong Sum(ulong sum, byte[] data, int start, int end)
        {
            for (int i = start; i < end; i += 4)
                sum = unchecked(sum + FlashImages.Be32(data, i));
            return sum;
        }

        static ulong Be64(byte[] data, int at)
        {
            return ((ulong)FlashImages.Be32(data, at) << 32) | FlashImages.Be32(data, at + 4);
        }

        public static MonitorState Correct(byte[] tune, string programReference, out string reason)
        {
            reason = null;
            string reference = FlashImages.Text(tune, 0x10, 12);
            if (reference != TuneReference)
            {
                reason = "This tune is version " + reference + ", not " + TuneReference + ".";
                return MonitorState.NotCorrected;
            }
            if (programReference != null && programReference != ProgramReference)
            {
                reason = "The program in this file is version " + programReference + ", not " + ProgramReference + ".";
                return MonitorState.NotCorrected;
            }
            ulong stored = Be64(tune, CalStored);
            if (stored >> 40 != 0x012345) //always 012345 in this version, anything else is a different layout
            {
                reason = "The place of the checksum holds " + stored.ToString("X16") + ", which is not a monitor checksum.";
                return MonitorState.NotCorrected;
            }
            ulong sum = Sum(Seed, tune, CalStart, CalEnd);
            if (sum == stored)
                return MonitorState.AlreadyRight;
            for (int i = 0; i < 8; ++i)
                tune[CalStored + i] = (byte)(sum >> (56 - 8 * i));
            return MonitorState.Corrected;
        }

        //Only checked, never corrected. True for unknown versions.
        public static bool ProgramSumRight(byte[] external, byte[] mpc)
        {
            if (FlashImages.ProgramReference(external) != ProgramReference)
                return true;
            ulong sum = Sum(Seed, mpc, 0xBAE8, 0xF5F8);
            sum = Sum(sum, external, 0x60630, 0x68C2C);
            sum = Sum(sum, mpc, 0x140, 0x2D4);
            return sum == Be64(external, 0x60600);
        }
    }

    public static class FlashImages
    {
        public const int TuneLength = 0x1D000, FullLength = 0x100000, MPCLength = 0x70000, ExternalProgramLength = 0x9FF40;

        public static uint Be32(byte[] data, int at)
        {
            return ((uint)data[at] << 24) | ((uint)data[at + 1] << 16) | ((uint)data[at + 2] << 8) | data[at + 3];
        }

        public static string Text(byte[] data, int at, int length)
        {
            return new string(Encoding.ASCII.GetString(data, at, length).Select(c => c >= ' ' && c < 127 ? c : '.').ToArray());
        }

        public static string ProgramReference(byte[] external)
        {
            return Text(external, 0x6031C, 12);
        }

        public static byte[] TuneOf(byte[] file)
        {
            return file.Length == FullLength ? file.Skip(0x40000).Take(TuneLength).ToArray() : file.ToArray();
        }

        public static byte[] PrepareTune(byte[] file, out MonitorState monitor, out string reason)
        {
            byte[] tune = TuneOf(file);
            if (tune.Length < TuneLength)
                throw new InvalidDataException("The tune is too short.");
            CheckTuneLayout(tune);

            Checksums_Signatures checksums = new Checksums_Signatures();
            //Order matters: monitor checksum, CRC, signature
            monitor = MonitorChecksum.Correct(tune, file.Length == FullLength ? ProgramReference(file) : null, out reason);
            tune = checksums.CorrectParameterChecksums(tune);
            return checksums.SignMS45Parameters(tune);
        }

        public static byte[] PrepareProgram(byte[] file, byte[] mpc)
        {
            if (file.Length != FullLength || mpc.Length != MPCLength)
                throw new InvalidDataException("One of the two files has the wrong length.");
            CheckProgramLayout(file);
            Checksums_Signatures checksums = new Checksums_Signatures();
            byte[] external = checksums.CorrectProgramChecksums(file.ToArray(), mpc);
            return checksums.SignMS45Program(external, mpc).Skip(0x60000).Take(ExternalProgramLength).ToArray();
        }

        //With a damaged checksum table the DME would refuse the file, but only after the erase
        static void CheckTuneLayout(byte[] tune)
        {
            uint count = Be32(tune, 0x104);
            bool good = count >= 1 && count <= 5;
            for (int i = 0; good && i < count; ++i)
            {
                long start = (long)Be32(tune, 0x108 + 8 * i) - 0xFFE40000, end = (long)Be32(tune, 0x10C + 8 * i) - 0xFFE40000;
                good = start >= 0 && end >= start && end < TuneLength;
            }
            uint signed = Be32(tune, 0x130);
            good = good && signed >= 1 && signed <= 2;
            for (int i = 0; good && i < signed; ++i)
            {
                long start = (long)Be32(tune, 0x134 + 8 * i) - 0xFFF40000, length = Be32(tune, 0x144 + 4 * i);
                good = start >= 0 && length > 0 && start + length <= TuneLength;
            }
            if (!good)
                throw new InvalidDataException("The checksum table in this tune is damaged. This is probably not an MS45 tune.");
        }

        static void CheckProgramLayout(byte[] file)
        {
            bool good = InFlash(Be32(file, 0x60008), Be32(file, 0x60010)) && InFlash(Be32(file, 0x6000C), Be32(file, 0x60014))
                     && InFlash(Be32(file, 0x60348), Be32(file, 0x6034C)) && InFlash(Be32(file, 0x60350), Be32(file, 0x60354));
            uint signed = Be32(file, 0x60030);
            good = good && signed >= 1 && signed <= 3;
            for (int i = 0; good && i < signed; ++i)
            {
                uint start = Be32(file, 0x60034 + 8 * i), length = Be32(file, 0x6004C + 4 * i);
                good = length > 0 && InFlash(start, (long)start + length - 1);
            }
            if (!good)
                throw new InvalidDataException("The checksum table in this program is damaged. This is probably not an MS45 full read.");
        }

        static bool InFlash(long start, long end)
        {
            return end >= start && ((start >= 0xFFF00000 && end <= 0xFFFFFFFF) || end < MPCLength);
        }
    }
}
