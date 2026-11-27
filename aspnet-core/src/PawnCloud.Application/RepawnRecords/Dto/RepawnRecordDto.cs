using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RepawnRecords.Dto
{
    public class RepawnRecordDto
    {
        public DateTime repawnDate { get; set; }
        public int numberOfTickets { get; set; }
        public decimal totalAmount { get; set; }
        public decimal totalCustody { get; set; }
        public decimal totalServiceCharge { get; set; }
        public decimal grandTotal { get; set; }

    }
}
