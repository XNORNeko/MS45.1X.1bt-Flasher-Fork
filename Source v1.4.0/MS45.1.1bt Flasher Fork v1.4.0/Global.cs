using System;
using System.Configuration;
using System.Reflection;


namespace MS45_Flasher
{
    public class Global //I know global variables are supposed to be bad, but I'm not a good enough programmer to get around them 
    {
        public const string Name = "MS45.1.1bt Flasher Fork";
        public static readonly string Version = "v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        public static string Title = Name + " " + Version;
        public static string VIN;
        public static string HW_Ref;
        public static string SW_Ref;
        public static string diagProtocol;
        public static string sgbd = ConfigurationManager.AppSettings["defaultSGBD"] ?? "D_MOTOR.GRP"; //default if the .config is missing
        public static string ecuPath = ConfigurationManager.AppSettings["ecuPath"] ?? @"C:\Ediabas\Ecu";
        public static string Port = ConfigurationManager.AppSettings["Port"] ?? "COM1";
        public static bool FastWrite = ConfigurationManager.AppSettings["FastWrite"] != "off";
        //I'd also like to add the ability to use a bluetooth interface
        public static byte[] openedFlash = null;
        public static byte[] openedMPC = null;
    }

}
