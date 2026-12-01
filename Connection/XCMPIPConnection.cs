using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Org.BouncyCastle.Crypto;
using Serilog;

namespace xcmp.connection
{
    public enum IPConnectionType
    {
        TCP,
        UDP,
    }
    
    public class XCMPIPConnection : XCMPBaseConnection
    {
        private string remoteAddress;
        private int remotePort;
        private TcpClient tcpClient;
        private NetworkStream tcpStream;
        private UdpClient udpClient;
        private IPEndPoint udpEndpoint;
        private IPConnectionType ipType;

        private CancellationTokenSource? ts;
        private Task? listenTask;
        
        /// <summary>
        /// Internal volatile status variable, can be edited across threads
        /// </summary>
        private volatile XCMPConnectionStatus status = XCMPConnectionStatus.DISCONNECTED;
        public XCMPConnectionStatus Status => status;

        public event EventHandler<byte[]>? OnReceive;
        public event EventHandler<Exception?>? ConnectionLost;

        public int Timeout { get; private set; }
        public bool IsStreamOriented => ipType == IPConnectionType.TCP;
        
        public XCMPIPConnection(string remoteAddress, int remotePort, IPConnectionType connectionType, int timeout = 1000)
        {
            this.remoteAddress = remoteAddress;
            this.remotePort = remotePort;
            this.ipType = connectionType;
            this.Timeout = timeout;
            status = XCMPConnectionStatus.DISCONNECTED;
        }

        public void Dispose()
        {
            Disconnect().GetAwaiter().GetResult();
            tcpStream?.Dispose();
            tcpClient?.Dispose();
            udpClient?.Dispose();
        }

        public Task Connect()
        {
            status = XCMPConnectionStatus.CONNECTING;

            if (ipType == IPConnectionType.TCP)
            {
                tcpClient = new TcpClient(remoteAddress, remotePort);
                tcpClient.SendTimeout = Timeout;
                tcpClient.ReceiveTimeout = Timeout;
                tcpStream = tcpClient.GetStream();
            }
            else
            {
                udpClient = new UdpClient(remotePort);
                udpClient.Client.ReceiveTimeout = Timeout;
                udpClient.Client.SendTimeout = Timeout;
                udpClient.Connect(remoteAddress, remotePort);
                udpEndpoint = new IPEndPoint(IPAddress.Parse(remoteAddress), remotePort);
            }
            // Start receiver task
            ts = new CancellationTokenSource();
            CancellationToken token = ts.Token;
            listenTask = Task.Run(() => listen(token));
            // We are connected
            status = XCMPConnectionStatus.CONNECTED;
            // Return completed task
            return Task.CompletedTask;
        }

        public async Task Disconnect()
        {
            // We're disconnecting
            status = XCMPConnectionStatus.DISCONNECTING;
            // Request cancellation
            ts?.Cancel();
            // Close the sockets
            tcpStream?.Close();
            tcpClient?.Close();
            udpClient?.Close();
            // Wait for the listener to exit
            if (listenTask != null)
            {
                try { await listenTask.WaitAsync(TimeSpan.FromSeconds(1)); }
                catch (Exception) { }
                listenTask = null;
            }
            // Dispose of the token source
            ts?.Dispose();
            ts = null;
            // We're disconnected
            status = XCMPConnectionStatus.DISCONNECTED;
        }

        /// <summary>
        /// Main listener thread for incoming messages
        /// </summary>
        /// <param name="token">cancellation token for ending the thread</param>
        /// <returns></returns>
        private async Task listen(CancellationToken token)
        {
            // Buffer for TCP data, UDP doesn't need this
            byte[] rxBuffer = new byte[4096];

            try
            {
                while (!token.IsCancellationRequested)
                {
                    // Storage for the received bytes
                    byte[] chunk;

                    if (ipType == IPConnectionType.TCP)
                    {
                        int bytesRead = await tcpStream!.ReadAsync(rxBuffer, token);

                        // A zero-byte read means the remote end closed the connection gracefully
                        if (bytesRead == 0)
                        {
                            Log.Warning("XCMP IP TCP connection closed by remote host");
                            fault(null);
                            return;
                        }

                        // Copy the data from our rx buffer to the chunk
                        chunk = rxBuffer.AsSpan(0, bytesRead).ToArray();
                    }
                    else
                    {
                        UdpReceiveResult udpResult = await udpClient!.ReceiveAsync(token);
                        chunk = udpResult.Buffer;   // already a fresh array per datagram
                    }

                    Log.Verbose("XCMP IP RX: {data}", Convert.ToHexString(chunk));
                    // Send out the next data chunk
                    dispatch(chunk);
                }
            }
            catch (OperationCanceledException)
            {
                Log.Debug("Stopping XCMP IP listener");
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                // Socket error while we weren't trying to disconnect
                Log.Error(ex, "XCMP IP listener failed");
                fault(ex);
            }
            // If the token was cancelled, exceptions from the socket being closed under us are expected and ignored

            Log.Verbose("XCMP IP Listener Stopped");
        }

        /// <summary>
        /// Hand received bytes to subscribers. Runs inline on the read loop, so message order is preserved.
        /// </summary>
        private void dispatch(byte[] chunk)
        {
            try
            {
                OnReceive?.Invoke(this, chunk);
            }
            catch (Exception ex)
            {
                // A bad packet or buggy subscriber must not kill the receive loop
                Log.Error(ex, "Unhandled exception in XCMP IP receive handler. Data: {data}", Convert.ToHexString(chunk));
            }
        }

        /// <summary>
        /// The link died without us asking it to
        /// </summary>
        private void fault(Exception? ex)
        {
            if (status == XCMPConnectionStatus.DISCONNECTING || status == XCMPConnectionStatus.DISCONNECTED)
                return;
            status = XCMPConnectionStatus.ERROR;
            ConnectionLost?.Invoke(this, ex);
        }

        public async Task Send(byte[] data)
        {
            if (ipType == IPConnectionType.TCP)
            {
                await tcpStream.WriteAsync(data, 0, data.Length);
            }
            else
            {
                await udpClient.SendAsync(data, data.Length);
            }
        }
    }
}