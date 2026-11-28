using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;

namespace WcfChatLibrary
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]

    public class ChatService : IChatService
    {
        private readonly List<ServerUser> _users = new List<ServerUser>();
        private readonly object _lock = new object();
        private int _nextId = 1;

        public int Connect(string username)
        {
            ServerUser user;
            lock (_lock)
            {
                user = new ServerUser
                {
                    Id = _nextId++,
                    Name = username,
                    OperationContext = OperationContext.Current
                };
                _users.Add(user);
            }

            Console.WriteLine($"[+] Підключився: {user.Name} (ID: {user.Id})");
            BroadcastMessage($"[Сервер]: {user.Name} приєднався до чату.");
            BroadcastUserList();

            return user.Id;
        }

        public void Disconnect(int userId)
        {
            ServerUser user;
            lock (_lock)
            {
                user = _users.FirstOrDefault(u => u.Id == userId);
                if (user != null)
                {
                    _users.Remove(user);
                }
            }

            if (user != null)
            {
                Console.WriteLine($"[-] Відключився: {user.Name} (ID: {user.Id})");
                BroadcastMessage($"[Сервер]: {user.Name} покинув чат.");
                BroadcastUserList();
            }
        }

        public void SendMessage(string message, int senderId, int? recipientId)
        {
            ServerUser sender;
            ServerUser recipient = null;

            lock (_lock)
            {
                sender = _users.FirstOrDefault(u => u.Id == senderId);
                if (sender == null)
                {
                    Console.WriteLine($"[!] Відправника з ID={senderId} не знайдено.");
                    return;
                }

                if (recipientId.HasValue)
                {
                    recipient = _users.FirstOrDefault(u => u.Id == recipientId.Value);
                }
            }

            string time = DateTime.Now.ToShortTimeString();

            if (recipientId.HasValue)
            {
                if (recipient != null)
                {
                    string privateMsg = $"{time} [Приватно від {sender.Name} до {recipient.Name}]: {message}";
                    Console.WriteLine(privateMsg);

                    SendToUser(recipient, privateMsg);
                    if (sender.Id != recipient.Id)
                    {
                        SendToUser(sender, privateMsg);
                    }
                }
            }
            else
            {
                string publicMsg = $"{time} [{sender.Name}]: {message}";
                Console.WriteLine(publicMsg);
                BroadcastMessage(publicMsg);
            }
        }

        private void BroadcastMessage(string message)
        {
            List<ServerUser> snapshot;
            lock (_lock)
            {
                snapshot = _users.ToList();
            }

            foreach (var user in snapshot)
            {
                SendToUser(user, message);
            }
        }

        private void BroadcastUserList()
        {
            List<ServerUser> snapshot;
            Dictionary<int, string> userDict;

            lock (_lock)
            {
                snapshot = _users.ToList();
                userDict = _users.ToDictionary(u => u.Id, u => u.Name);
            }

            foreach (var user in snapshot)
            {
                try
                {
                    user.OperationContext.GetCallbackChannel<IChatCallback>().UpdateUserList(userDict);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Помилка списку для {user.Name}]: {ex.Message}");
                    RemoveDeadUser(user);
                }
            }
        }

        private void SendToUser(ServerUser user, string message)
        {
            try
            {
                user.OperationContext.GetCallbackChannel<IChatCallback>().ReceiveMessage(message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Помилка відправки до {user.Name}]: {ex.Message}");
                RemoveDeadUser(user);
            }
        }

        private void RemoveDeadUser(ServerUser user)
        {
            lock (_lock)
            {
                _users.Remove(user);
            }
        }
    }
}