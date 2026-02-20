using System;
using System.Configuration;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;

namespace WScale
{
    class Program
    {
        static SerialPort _port;

        static void Main(string[] args)
        {
            try
            {
                //string portName = ConfigurationManager.AppSettings["PORT_NAME"];
                string portName = ConfigurationManager.AppSettings["PORT_NAME"];

                if (string.IsNullOrEmpty(portName))
                {
                    Console.WriteLine("PortName is missing in config!");
                    Console.ReadLine();
                    return;
                }
                int baudRate = int.Parse(ConfigurationManager.AppSettings["BAUDRATE"]);
                int dataBits = int.Parse(ConfigurationManager.AppSettings["DATABITS"]);
                int delayTime = int.Parse(ConfigurationManager.AppSettings["DELAY_TIME"]);

                _port = new SerialPort(portName, baudRate, Parity.None, dataBits, StopBits.One);
                _port.Open();

                Console.WriteLine("Scale Service Started...");
                int count = 0;
                while (count==0)
                {
                    try
                    {
                        string rawWeight = _port.ReadLine();

                        // Remove all non-printable characters
                        string cleanedWeight = new string(rawWeight
                            .Where(c => !char.IsControl(c))
                            .ToArray())
                            .Trim();

                        Console.WriteLine("Weight: " + cleanedWeight);

                        UploadToFtp(cleanedWeight);

                        Thread.Sleep(delayTime);
                        count++;

                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Read Error: " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Fatal Error: " + ex.Message);
            }
            
        // clean shutdown
        _port.Close();
        Console.WriteLine("Execution stopped.");
        }

        static void UploadToFtp(string weight)
        {
            try
            {
                string ftpUrl = ConfigurationManager.AppSettings["FTP_URL"];
                string ftpUser = ConfigurationManager.AppSettings["FTP_USER"];
                string ftpPass = ConfigurationManager.AppSettings["FTP_PASS"];
                string machineId = ConfigurationManager.AppSettings["MACHINE_MACID"];

                string fileName = machineId + ".txt";
                //string fileName = "NIM001.txt";
                string fullPath = ftpUrl + "/AxScale_NIM001/" + fileName;

                FtpWebRequest request = (FtpWebRequest)WebRequest.Create(fullPath);
                request.Method = WebRequestMethods.Ftp.UploadFile;
                request.Credentials = new NetworkCredential(ftpUser, ftpPass);

                byte[] fileContents = Encoding.UTF8.GetBytes(weight);
                request.ContentLength = fileContents.Length;

                using (Stream requestStream = request.GetRequestStream())
                {
                    requestStream.Write(fileContents, 0, fileContents.Length);
                }

                using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
                {
                    Console.WriteLine("Uploaded: " + response.StatusDescription);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("FTP Error: " + ex.Message);
            }
        }
    }
}
