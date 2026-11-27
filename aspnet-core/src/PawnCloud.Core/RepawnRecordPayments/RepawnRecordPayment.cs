using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;
using PawnCloud.RepawnRecords;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RepawnRecordPayments
{
    public class RepawnRecordPayment : FullAuditedEntity<int>, IMayHaveTenant
    {
        public virtual int? TenantId { get; set; }
        public virtual int? RepawnRecord { get; set; }
        [ForeignKey("RepawnRecord")]
        public RepawnRecord RepawnRecordFk { get; set; }
        public decimal amount { get; set; }
        public virtual int? PaymentMethod { get; set; } // Get option from Basic code with type Payment Method
        public RepawnRecordPayment() { }
        public RepawnRecordPayment(int? repawnRecord, decimal amount, int? paymentMethod)
        {
            RepawnRecord = repawnRecord;
            this.amount = amount;
            PaymentMethod = paymentMethod;
        }

    }
}
