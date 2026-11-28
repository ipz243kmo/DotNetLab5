using System.Collections.Generic;
using System.ServiceModel;

namespace WcfChatLibrary
{
    [ServiceContract(CallbackContract = typeof(IChatCallback))]
    public interface IChatService
    {
        [OperationContract]
        int Connect(string username);

        [OperationContract]
        void Disconnect(int userId);

        [OperationContract(IsOneWay = true)]
        void SendMessage(string message, int senderId, int? recipientId);
    }

    public interface IChatCallback
    {
        [OperationContract(IsOneWay = true)]
        [TransactionFlow(TransactionFlowOption.NotAllowed)]
        void ReceiveMessage(string formattedMessage);

        [OperationContract(IsOneWay = true)]
        [TransactionFlow(TransactionFlowOption.NotAllowed)]
        void UpdateUserList(Dictionary<int, string> onlineUsers);
    }
}