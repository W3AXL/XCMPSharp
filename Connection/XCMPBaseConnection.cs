using xcmp;

namespace xcmp.connection
{

    public enum XCMPConnectionStatus
    {
        DISCONNECTED,
        CONNECTING,
        CONNECTED,
        DISCONNECTING,
        ERROR
    }

    public interface XCMPBaseConnection : IDisposable
    {
        /// <summary>
        /// Whether the XCMP connection is currently established
        /// </summary>
        public XCMPConnectionStatus Status { get; }
        /// <summary>
        /// Command timeout
        /// </summary>
        public int Timeout { get; }
        /// <summary>
        /// Whether the underlying transport is a byte stream, meaning partial or multiple messages
        /// can be received at a time
        /// </summary>
        public bool IsByteStream { get; }

        /// <summary>
        /// Event handler called when new bytes are available from the transport
        /// </summary>
        public event EventHandler<byte[]> OnReceive;
        /// <summary>
        /// Event handler called when the underlying transport link dies unexpectedly
        /// </summary>
        public event EventHandler<Exception?>? OnConnectionLost;
        
        public Task Connect();
        public Task Disconnect();
        public Task Send(byte[] data);
    }
}