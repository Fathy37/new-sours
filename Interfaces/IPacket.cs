using System;

namespace MessiProject.Interfaces
{
    public interface IPacket
    {
        byte[] ToArray();
        void Deserialize(byte[] buffer);
        void Send(Client.GameClient client);
    }
}
