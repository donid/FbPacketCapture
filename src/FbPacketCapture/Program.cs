using System.Diagnostics;
using System.IO.Pipes;
using System.Net;

using AdysTech.CredentialManager;

using CommandLine;

using FboxSharp;

namespace FbPacketCapture
{

	internal class Program
	{
		private static void Main(string[] args)
		{
			ParserResult<CommandLineOptions> res = Parser.Default.ParseArguments<CommandLineOptions>(args);
			CommandLineOptions options = res.Value;
			if (res.Tag == ParserResultType.NotParsed)
			{
				string errors = string.Join(", ", res.Errors.Select(e => e.Tag.ToString()));
				Console.WriteLine("Commandline parser error(s): " + errors);
				return;
			}

			string wiresharkExePath = options.WiresharkExePath;
			if (!File.Exists(wiresharkExePath))
			{
				Console.WriteLine("WiresharkExePath - file not found: '" + wiresharkExePath + "'");
				return;
			}

			string credManTarget = options.CredManTarget;
			Console.WriteLine($"Using CredManTarget: '{credManTarget}'");

			NetworkCredential? savedCredential = CredentialManager.GetCredentials(credManTarget);
			if (savedCredential == null)
			{
				// null: Credentials not found
				Console.WriteLine($"Credentials for Internet or network address '{credManTarget}' not found");

				string dialogCaption = "FbPacketCapture";
				string message = "Enter credentials of a FritzBox user account" + Environment.NewLine + "with permission to change FritzBox settings";

				bool credentialsShouldBeSaved = true;// false: 'save cred' checkbox will be hidden!
				NetworkCredential? enteredCredentials = CredentialManager.PromptForCredentials(credManTarget, ref credentialsShouldBeSaved, message, dialogCaption);
				if (enteredCredentials == null)
				{
					// user clicked 'cancel'
					Console.WriteLine($"Credentials input was cancelled - stopping.");
					return;
				}
				if (credentialsShouldBeSaved)
				{
					CredentialManager.SaveCredentials(credManTarget, enteredCredentials);
					Console.WriteLine($"Credentials have been saved.");
				}
				savedCredential = enteredCredentials;
			}

			// see interface_names.txt or: https://github.com/jpluimers/fritzcap/blob/master/fritzcap-interfaces-table.md
			// "3-0" "Routing-Interface" -> voip-captures were incomplete!!! had a lot of gaps
			string interfaceName = options.InterfaceName;//"2-1";// "InternetConnection-Interface"
			Console.WriteLine($"Using interface name: '{interfaceName}'");


			Console.WriteLine("Press any key to exit after capture has stopped");
			Console.WriteLine("Getting session-id...");

			FboxConnectionSettings loginData = new FboxConnectionSettings(savedCredential.UserName, savedCredential.Password);
			FboxClient fbClient = new FboxClient(loginData);

			string sessionId;
			try
			{
				sessionId = fbClient.GetSessionIdAsync().GetAwaiter().GetResult();
				if (sessionId == string.Empty)
				{
					Console.WriteLine("Received empty session-id - probably username is wrong");
					return;
				}
			}
			catch (FboxSharpException ex)
			{
				Console.WriteLine("Unable to get a session-id: " + ExceptionMessages(ex));
				return;
			}

			CancellationTokenSource cts = new CancellationTokenSource();
			Stream input = fbClient.GetPcapStreamAsync(sessionId, interfaceName, cts).GetAwaiter().GetResult();

			const int bufferSize = 81920;
			string captureFilePath = options.CaptureFilePath??"";
			if (captureFilePath=="")
			{
				const string pipeName = "FritzCapturePipe";
				var output = new NamedPipeServerStream(pipeName); // Wireshark needs a named pipe
				Console.WriteLine("Starting Wireshark...");
				Process.Start(wiresharkExePath, @"-k -i\\.\pipe\" + pipeName);
				output.WaitForConnection();
				input.CopyToAsync(output, bufferSize, cts.Token);
			}
			else
			{
				if (File.Exists(captureFilePath))
				{
					Console.WriteLine("Capture file already exists: '" + captureFilePath + "' - please delete it first.");
					return;
				}
				Console.WriteLine("Saving pcap-file - press any key to stop");
				FileStream output = File.Create(captureFilePath);
				input.CopyToAsync(output, bufferSize, cts.Token);
			}

			Console.ReadKey();
			cts.Cancel();
		}

		//recursive!
		private static string ExceptionMessages(Exception ex)
		{
			if (ex.InnerException == null)
			{
				return ex.Message;
			}

			return ex.Message + " / " + ExceptionMessages(ex.InnerException);
		}

	}
}
