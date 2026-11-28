using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WcfChatLibrary;

namespace WcfChatClient
{
    [CallbackBehavior(UseSynchronizationContext = false)]
    public partial class MainWindow : Window, IChatCallback
    {
        private IChatService _client;
        private DuplexChannelFactory<IChatService> _factory;
        private int _userId = -1;
        private bool _isConnected = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void ConnectUser()
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                MessageBox.Show("Введіть ім'я користувача!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                InstanceContext context = new InstanceContext(this);
                NetNamedPipeBinding binding = new NetNamedPipeBinding(NetNamedPipeSecurityMode.None);
                EndpointAddress address = new EndpointAddress("net.pipe://localhost/ChatService");

                _factory = new DuplexChannelFactory<IChatService>(context, binding, address);
                _client = _factory.CreateChannel();

                _userId = _client.Connect(txtUsername.Text.Trim());
                _isConnected = true;

                txtUsername.IsEnabled = false;
                btnConnect.Content = "Відключитися";
                btnSend.IsEnabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не вдалося підключитися до сервера: " + ex.Message);
            }
        }

        private void DisconnectUser()
        {
            if (_isConnected)
            {
                try
                {
                    _client.Disconnect(_userId);
                    _factory.Close();
                }
                catch
                {
                    _factory?.Abort();
                }

                _isConnected = false;
                _userId = -1;
                txtUsername.IsEnabled = true;
                btnConnect.Content = "Підключитися";
                btnSend.IsEnabled = false;
                lbUsers.ItemsSource = null;
            }
        }

        private void btnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (_isConnected) DisconnectUser();
            else ConnectUser();
        }

        private void btnSend_Click(object sender, RoutedEventArgs e)
        {
            SendCurrentMessage();
        }

        private void txtMessage_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _isConnected)
            {
                SendCurrentMessage();
            }
        }

        private void SendCurrentMessage()
        {
            if (!_isConnected || string.IsNullOrWhiteSpace(txtMessage.Text)) return;

            try
            {
                int? recipientId = null;
                if (lbUsers.SelectedItem is KeyValuePair<int, string> selectedUser)
                {
                    recipientId = selectedUser.Key;
                }

                _client.SendMessage(txtMessage.Text, _userId, recipientId);
                txtMessage.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка при відправці повідомлення: " + ex.Message);
            }
        }

        public void ReceiveMessage(string formattedMessage)
        {
            Dispatcher.Invoke(() =>
            {
                lbChat.Items.Add(formattedMessage);
                if (lbChat.Items.Count > 0)
                {
                    lbChat.ScrollIntoView(lbChat.Items[lbChat.Items.Count - 1]);
                }
            });
        }

        public void UpdateUserList(Dictionary<int, string> onlineUsers)
        {
            Dispatcher.Invoke(() =>
            {
                var selectedKey = lbUsers.SelectedValue;
                lbUsers.ItemsSource = onlineUsers;
                if (selectedKey != null && onlineUsers.ContainsKey((int)selectedKey))
                {
                    lbUsers.SelectedValue = selectedKey;
                }
            });
        }

        private void lbUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lbUsers.SelectedItem is KeyValuePair<int, string> user)
            {
                lblTarget.Text = $"Кому: {user.Value}";
            }
            else
            {
                lblTarget.Text = "Кому: Всім";
            }
        }

        private void btnClearSelection_Click(object sender, RoutedEventArgs e)
        {
            lbUsers.SelectedItem = null;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            DisconnectUser();
        }
    }
}