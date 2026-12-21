namespace CashReg.Models
{
    /// <summary>
    /// 4.5.3 Օպերատորի ելքի հարցումը (ՀԴՄ-ն պատասխան չի ուղարկում)
    /// </summary>
    public class RequestLogoff
    {
        /// <summary>
        /// Հարցման հերթական համարը
        /// </summary>
        public int seq { get; private set; }

        /// <summary>
        /// Ստեղծում է ելքի հարցումը
        /// </summary>
        /// <param name="seqValue">Հարցման հերթական համարը</param>
        public RequestLogoff(int seqValue)
        {
            seq = seqValue;
        }
    }
}
