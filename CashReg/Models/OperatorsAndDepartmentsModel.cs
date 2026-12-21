namespace CashReg.Models
{
    /// <summary>
    /// Օպերատորների և բաժինների ցուցակի ստացման հարցումը (գործողության կոդ 1)
    /// </summary>
    public class RequestGetOperatorsAndDeps
    {
        /// <summary>
        /// ՀԴՄ-ի հետ կապի գաղտնաբառը
        /// </summary>
        public string password { get; private set; }
        /// <summary>
        /// Ստեղծում է հարցումը
        /// </summary>
        /// <param name="pas">ՀԴՄ-ի հետ կապի գաղտնաբառը</param>
        public RequestGetOperatorsAndDeps(string pas)
        {
            password = pas;
        }
    }
}
