namespace CashReg.Models
{
    /// <summary>
    /// emark կոդի ստուգման հարցումը (գործողության կոդ 16)
    /// </summary>
    public class RequestCheckEmark
    {
        /// <summary>
        /// Հարցման հերթական համարը
        /// </summary>
        public int seq { get; private set; }

        /// <summary>
        /// emark կոդ 
        /// • ՀԴՄ–ին փոխանցվող emark կոդերի նիշերի քանակը պետք է լինի
        /// նվազագույն 29 (ներառյալ) և առավելագույն 110 (ներառյալ)
        /// • emark կոդերը պետք է պարունակեն միայն ASCII աղյուսակի սիմվոլներ,
        /// ASCII կոդ 33-ից(ներառյալ) մինչև ASCII կոդ 126 (ներառյալ) և ASCII կոդ 29։
        /// Կոդի մեջ առկա " սիմվոլը պետք է փոխարինել \"-ով, \ սիմվոլը պետք է
        /// փոխարինել \\ -ով, իսկ ASCII կոդ 29-ը պետք է փոխարինել \u001d –ով
        /// </summary>
        public string eMark { get; private set; }

        /// <summary>
        /// Ստեղծում է ստուգման հարցումը
        /// </summary>
        /// <param name="seqValue">Հարցման հերթական համարը</param>
        /// <param name="emark">Ստուգվող emark կոդը</param>
        public RequestCheckEmark(int seqValue, string emark)
        {
            seq = seqValue;
            eMark = emark;
        }
    }
}
