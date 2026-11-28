using Abp.Application.Services.Dto;
using PawnCloud.RepawnRecordPayments.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RepawnRecords.Dto
{
    public class CreateOrEditRepawnRecordDto : EntityDto<int?>
    {
        public DateTime repawnDate { get; set; }
        public int numberOfTickets { get; set; }
        public decimal totalAmount { get; set; }
        public decimal totalCustody { get; set; }
        public decimal totalServiceCharge { get; set; }
        public decimal totalDiscount { get; set; }
        public decimal grandTotal { get; set; }
        public List<RepawnRecordPaymentDto> payments { get; set; } = new List<RepawnRecordPaymentDto>();

        public CreateOrEditRepawnRecordDto() { }
        public CreateOrEditRepawnRecordDto(int? id, DateTime repawnDate, int numberOfTickets, decimal totalAmount, decimal totalCustody,
             decimal totalServiceCharge, decimal grandTotal)
        {
            this.Id = id;
            this.repawnDate = repawnDate;
            this.numberOfTickets = numberOfTickets;
            this.totalAmount = totalAmount;
            this.totalCustody = totalCustody;
            this.totalServiceCharge = totalServiceCharge;
            this.grandTotal = grandTotal;
        }
    }
}
