using Oathx.Rpc;

public sealed class ReplyObserver
{
    public int count;

    [RpcServerCallClient(XRpcType.Tcp)]
    public void EnterHome(HomeServerReply reply)
    {
        count++;
    }
}

public sealed class RecordingSession : XNetSession
{
    public ReqEnterHome request;
    public int packets;
    public bool closed;

    public override void SendPacket(XNetPacket packet)
    {
        try
        {
            packet.Finish();
            request = (ReqEnterHome)XNetUtility.Deserialize(packet, new[] { typeof(ReqEnterHome) })[0];
            packets++;
        }
        finally
        {
            XNetPacketPool.Recycle(packet);
        }
    }

    public override void Send(int hash, params object[] args)
    {
        throw new NotSupportedException();
    }

    public override void Send(string name, params object[] args)
    {
        throw new NotSupportedException();
    }

    public override void PostPacket(XNetPacket packet)
    {
        throw new NotSupportedException();
    }

    public override bool Connected()
    {
        return !closed;
    }

    public override void Close()
    {
        closed = true;
    }

    public override void Disconnect()
    {
        Close();
    }
}

public sealed class CustomHashProtocol
{
    [RpcClientCallServer(XRpcType.Tcp, 123456)]
    public void CustomHash(int value) { }
}

public sealed class CustomHashServer
{
    [RpcOfflineCallLocal]
    public void CustomHash(int value)
    {
        XNetRpc.CallLocal(XRpcType.Tcp, nameof(CustomHash), value + 1);
    }
}

public sealed class CustomHashReceiver
{
    public int value;

    [RpcServerCallClient(XRpcType.Tcp, 123456)]
    public void CustomHash(int number)
    {
        value = number;
    }
}
