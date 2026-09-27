using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using CommandLine;

namespace FbPacketCapture
{
	public class CommandLineOptions
	{

		//[Value(0, MetaName = "EncryptedPasswordFromBackupFile")]
		[Option('t', "CredManTarget", Required = false, Default = "FbPacketCapture_User_FritzBox", HelpText = "Target-name of the credentials stored in Windows Credential-Manager to be used for FritzBox log-in")]
		public string CredManTarget { get; } = "FbPacketCapture_User_FritzBox";

		[Option('w', "WiresharkExePath", Required = false, Default = @"C:\Program Files\Wireshark\Wireshark.exe", HelpText = "Full path to 'Wireshark.exe'")]
		public string WiresharkExePath { get; } = @"C:\Program Files\Wireshark\Wireshark.exe";

		[Option('c', "CaptureFilePath", Required = false, Default = @"", HelpText = "Full path to where the capture should be saved")]
		public string CaptureFilePath { get; } = "";

		[Option('i', "InterfaceName", Required = false, Default = "2-1", HelpText = "Name of FritzBox network interface - default: '2-1'='InternetConnection-Interface'")]
		public string InterfaceName { get; } = "2-1";


		public CommandLineOptions(string credManTarget, string wiresharkExePath, string captureFilePath, string interfaceName)
		{
			CredManTarget = credManTarget;
			WiresharkExePath = wiresharkExePath;
			CaptureFilePath = captureFilePath;
			InterfaceName = interfaceName;
		}


		/*
		[Usage(ApplicationAlias = "yourapp")]
		public static IEnumerable<Example> Examples
		{
			get
			{
				return new List<Example>()
				{
					new Example(
						"example description",
						new CommandLineOptions("hjhg/(=", @"c:\wordlist.txt")
						)
				};
			}
		}
		*/

	}
}
