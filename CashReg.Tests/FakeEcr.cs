using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Web.Script.Serialization;
using CashReg.Helper;

namespace CashReg.Tests
{
    /// <summary>
    /// Ինչպես է կեղծ ՀԴՄ-ն վարվում հարցումների հետ
    /// </summary>
    public enum FakeEcrMode
    {
        /// <summary>Ամեն ինչին պատասխանում է Ok</summary>
        Ok,
        /// <summary>Մուտքից հետո պատասխանում է ErrorCode-ով</summary>
        Error,
        /// <summary>Մուտքի հարցումից հետո փակում է կապը</summary>
        CloseOnLogin,
        /// <summary>Մուտքի պատասխանի գլխագրից հետո, մարմնի փոխարեն, փակում է կապը</summary>
        CloseInLoginBody,
        /// <summary>Մուտքից հետո, հաջորդ հարցման ժամանակ, փակում է կապը (FIN)</summary>
        Close,
        /// <summary>Մուտքից հետո, հաջորդ հարցման ժամանակ, ընդհատում է կապը (RST)</summary>
        Reset,
        /// <summary>Հաստատում է գործողությունը, բայց փակում է կապը մինչև պատասխանի մարմնի ավարտը</summary>
        CloseInBody
    }

    /// <summary>
    /// Կեղծ ՀԴՄ՝ localhost-ի պատահական պորտի վրա։ Իրական սարք և ցանց պետք չէ
    /// </summary>
    public sealed class FakeEcr : IDisposable
    {
        public const string Password = "test";
        public const int LoginCode = 2;
        public const int LogoutCode = 3;

        private readonly TcpListener _listener;
        private readonly object _sync = new object();
        private readonly List<int> _codes = new List<int>();
        private readonly List<KeyValuePair<int, byte[]>> _requests = new List<KeyValuePair<int, byte[]>>();
        private static readonly byte[] SessionKey = Encryption.GetSHA256Hash("session");
        private int _active;

        public FakeEcr(FakeEcrMode mode = FakeEcrMode.Ok)
        {
            Mode = mode;
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            new Thread(Accept) { IsBackground = true }.Start();
        }

        public int Port { get; private set; }
        public FakeEcrMode Mode { get; set; }
        /// <summary>Error ռեժիմի պատասխանի կոդը</summary>
        public int ErrorCode { get; set; }
        /// <summary>Որքան է տևում գործողությունը</summary>
        public int OperationMs { get; set; }
        /// <summary>Մերժել երկրորդ միաժամանակյա կապը</summary>
        public bool SingleConnection { get; set; }

        /// <summary>Հաջող պատասխանի JSON մարմինը՝ ըստ գործողության կոդի (չկա՝ միայն գլխագիր)</summary>
        public readonly Dictionary<int, string> Bodies = new Dictionary<int, string>();

        public int Refused { get; private set; }
        public int MaxActive { get; private set; }
        /// <summary>Ստացված հարցումների կոդերը՝ հերթականությամբ</summary>
        public int[] Codes { get { lock (_sync) return _codes.ToArray(); } }

        public IEnumerable<int> Operations
        {
            get { return Array.FindAll(Codes, c => c != LoginCode && c != LogoutCode); }
        }

        /// <summary>Նշված գործողության ստացված հարցումները՝ վերծանված</summary>
        public IDictionary<string, object>[] Requests(int code)
        {
            lock (_sync)
                return _requests.Where(r => r.Key == code)
                    .Select(r => (IDictionary<string, object>)new JavaScriptSerializer().DeserializeObject(Encryption.DecryptString3Des(r.Value, SessionKey)))
                    .ToArray();
        }

        public void Dispose()
        {
            _listener.Stop();
        }

        /// <summary>Կարգավորումներ՝ նշված պորտին միանալու համար</summary>
        public static EcrSettings Settings(int port)
        {
            return new EcrSettings { Ip = "127.0.0.1", Port = port, Password = Password, EcrCashier = new EcrCashier(3, "3") };
        }

        /// <summary>localhost-ի ազատ պորտ, որին ոչ ոք չի լսում</summary>
        public static int FreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try { return ((IPEndPoint)listener.LocalEndpoint).Port; }
            finally { listener.Stop(); }
        }

        private void Accept()
        {
            try
            {
                while (true)
                {
                    var client = _listener.AcceptTcpClient();
                    new Thread(() => Serve(client)) { IsBackground = true }.Start();
                }
            }
            catch (SocketException) { }
            catch (InvalidOperationException) { }
        }

        private void Serve(TcpClient client)
        {
            bool refuse;
            lock (_sync)
            {
                _active++;
                MaxActive = Math.Max(MaxActive, _active);
                refuse = SingleConnection && _active > 1;
                if (refuse) Refused++;
            }
            try
            {
                if (refuse)
                {
                    Abort(client);
                    return;
                }
                client.ReceiveTimeout = 10000;
                var stream = client.GetStream();
                while (Answer(client, stream, ReadRequest(stream))) { }
            }
            catch (Exception)
            {
                // Կլիենտն անջատվել է
            }
            finally
            {
                lock (_sync) _active--;
                client.Close();
            }
        }

        /// <returns>false, եթե կապը պետք է փակվի</returns>
        private bool Answer(TcpClient client, NetworkStream stream, int code)
        {
            if (code == LogoutCode) return false;
            // Օպերատորների ցանկը (1) ուղարկվում է առանց մուտքի, ուստի դրա վրա էլ են ազդում մուտքի ռեժիմները
            if (code == LoginCode || code == 1)
            {
                if (Mode == FakeEcrMode.CloseOnLogin) return false;
                var body = Encryption.EncryptString3Des(
                    "{\"key\":\"" + Convert.ToBase64String(SessionKey) + "\"}", Encryption.GetSHA256Hash(Password));
                stream.Write(Header(200, body.Length), 0, 11);
                if (Mode == FakeEcrMode.CloseInLoginBody) return false;
                stream.Write(body, 0, body.Length);
                return true;
            }

            if (OperationMs > 0) Thread.Sleep(OperationMs);
            switch (Mode)
            {
                case FakeEcrMode.Close:
                    return false;
                case FakeEcrMode.Reset:
                    Abort(client);
                    return false;
                case FakeEcrMode.CloseInBody:
                    stream.Write(Header(200, 16), 0, 11);
                    stream.Write(new byte[] { 1, 2, 3 }, 0, 3);
                    return false;
                case FakeEcrMode.Error:
                    stream.Write(Header(ErrorCode, 0), 0, 11);
                    return true;
                default:
                    string json;
                    var answer = Bodies.TryGetValue(code, out json) ? Encryption.EncryptString3Des(json, SessionKey) : new byte[0];
                    stream.Write(Header(200, answer.Length), 0, 11);
                    stream.Write(answer, 0, answer.Length);
                    return true;
            }
        }

        private int ReadRequest(NetworkStream stream)
        {
            var header = Read(stream, 12);
            var body = Read(stream, (header[10] << 8) | header[11]);
            lock (_sync)
            {
                _codes.Add(header[8]);
                _requests.Add(new KeyValuePair<int, byte[]>(header[8], body));
            }
            return header[8];
        }

        private static byte[] Read(NetworkStream stream, int count)
        {
            var buffer = new byte[count];
            var received = 0;
            while (received < count)
            {
                var read = stream.Read(buffer, received, count - received);
                if (read == 0) throw new InvalidOperationException("closed");
                received += read;
            }
            return buffer;
        }

        private static byte[] Header(int code, int length)
        {
            return new byte[] { 0, 5, 0, 0, 0, (byte)(code >> 8), (byte)code, (byte)(length >> 8), (byte)length, 0, 0 };
        }

        private static void Abort(TcpClient client)
        {
            client.Client.LingerState = new LingerOption(true, 0);
            client.Client.Close();
        }
    }
}
