using System;
using System.ServiceModel;
using System.Text;
using WcfChatLibrary;

namespace WcfChatServer
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            Uri baseAddress = new Uri("net.pipe://localhost/ChatService");

            using (ServiceHost host = new ServiceHost(typeof(ChatService), baseAddress))
            {
                NetNamedPipeBinding binding = new NetNamedPipeBinding(NetNamedPipeSecurityMode.None);
                host.AddServiceEndpoint(typeof(IChatService), binding, "");

                host.Open();
                Console.WriteLine("Сервер чату запущено на " + baseAddress);
                Console.WriteLine("Натисніть Enter для зупинки сервера...");
                Console.ReadLine();
            }
        }
    }
}