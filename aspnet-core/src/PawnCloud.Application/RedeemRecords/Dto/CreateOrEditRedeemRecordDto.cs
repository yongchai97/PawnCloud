using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RedeemRecords.Dto
{
    public class CreateOrEditRedeemRecordDto : EntityDto<int?>
    {
        public string redeemedBy { get; set; }
        public DateTime redeemedDate { get; set; }
        public int numberOfTickets { get; set; }
        public decimal totalAmount { get; set; }
        public decimal totalCustody { get; set; }
        public decimal grandTotal { get; set; }
        public decimal totalDiscount { get; set; }
        public CreateOrEditRedeemRecordDto() { }
        public CreateOrEditRedeemRecordDto(int? id, string redeemedBy, DateTime redeemedDate, int numberOfTickets,
            decimal totalAmount, decimal totalCustody,  decimal grandTotal, decimal totalDiscount)
        {
            this.Id = id;
            this.redeemedBy = redeemedBy;
            this.redeemedDate = redeemedDate;
            this.numberOfTickets = numberOfTickets;
            this.totalAmount = totalAmount;
            this.totalCustody = totalCustody;
            this.grandTotal = grandTotal;
            this.totalDiscount = totalDiscount;
        }

    }
}
