using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;
using PawnCloud.PawnTickets;
using PawnCloud.RedeemRecords;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RedeemPayments
{
    public class RedeemPayment : FullAuditedEntity<int>, IMayHaveTenant
    {
        public virtual int? TenantId { get; set; }
        public virtual int? RedeemRecord { get; set; }
        [ForeignKey("RedeemRecord")]

        public RedeemRecord RedeemRecordFk { get; set; }


        public decimal amount { get; set; }
        public virtual int? PaymentMethod { get; set; } // Get option from Basic code with type Payment Method

        public RedeemPayment() { }
        public RedeemPayment(int? redeemRecord, decimal amount, int? paymentMethod)
        {
            RedeemRecord = redeemRecord;
            this.amount = amount;
            PaymentMethod = paymentMethod;
        }
    }
}
