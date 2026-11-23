using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RedeemPayments.Dto
{
    public class RedeemPaymentDto : EntityDto<int?>
    {
        public virtual int? RedeemRecord { get; set; }
        public decimal amount { get; set; }
        public virtual int? PaymentMethod { get; set; } // Get option from Basic code with type Payment Method

        public RedeemPaymentDto() { }
        public RedeemPaymentDto(int? id, int? redeemRecord, decimal amount, int? paymentMethod)
        {
            Id = id;
            RedeemRecord = redeemRecord;
            this.amount = amount;
            PaymentMethod = paymentMethod;
        }
    }
}
