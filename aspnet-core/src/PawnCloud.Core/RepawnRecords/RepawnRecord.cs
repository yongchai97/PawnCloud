using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RepawnRecords
{
    public class RepawnRecord : FullAuditedEntity<int>, IMayHaveTenant
    {
        public virtual int? TenantId { get; set; }
        public DateTime repawnDate { get; set; }
        public int numberOfTickets { get; set; }
        public decimal totalAmount { get; set; }
        public decimal totalCustody { get; set; }
        public decimal totalServiceCharge { get; set; }
        public decimal grandTotal { get; set; }

        public RepawnRecord() { }
        public RepawnRecord(DateTime repawnDate, int numberOfTickets, decimal totalAmount, decimal totalCustody,
             decimal totalServiceCharge, decimal grandTotal)
        {
            this.repawnDate = repawnDate;
            this.numberOfTickets = numberOfTickets;
            this.totalAmount = totalAmount;
            this.totalCustody = totalCustody;
            this.totalServiceCharge = totalServiceCharge;
            this.grandTotal = grandTotal;
        }

    }
}
