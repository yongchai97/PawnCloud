using Abp.Application.Services.Dto;
using Abp.Domain.Entities;
using PawnCloud.RedeemRecords.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.PawnTickets.Dto
{
    public class PawnTicketWithRedeemStatusDto : EntityDto<int?>
    {
        public string TicketNo { get; set; }
        public int? Customer { get; set; }
        public decimal weight { get; set; }
        public decimal value { get; set; }
        public DateTime pledgedDate { get; set; }
        public DateTime expiryDate { get; set; }
        public decimal amount { get; set; }
        public decimal monthlyCustody { get; set; }
        public decimal serviceCharge { get; set; }
        public string slotNumber { get; set; }
        public virtual int? GeneralSetup { get; set; }
        public decimal amountPerGram { get; set; }
        public decimal discount { get; set; }
        public string status { get; set; }
        public int monthDifference { get; set; }

        public CreateOrEditRedeemRecordDto CreateOrEditRedeemRecordDto { get; set; }
        public RedeemRecordTicketDto RedeemRecordTicketDto { get; set; }
        public List<CustomerPawnItemDto> PawnItems { get; set; } = new List<CustomerPawnItemDto>();

        public PawnTicketWithRedeemStatusDto() { }
        public PawnTicketWithRedeemStatusDto(int? id, string ticketNo, int? customer, decimal weight, decimal value,
            DateTime pledgedDate, DateTime expiryDate, decimal amount, decimal monthlyCustody,
            decimal serviceCharge, string slotNumber, int? generalSetup, decimal amountPerGram, decimal discount,
            string status, int monthDifference)
        {
            Id = id;
            TicketNo = ticketNo;
            Customer = customer;
            this.weight = weight;
            this.value = value;
            this.pledgedDate = pledgedDate;
            this.expiryDate = expiryDate;
            this.amount = amount;
            this.monthlyCustody = monthlyCustody;
            this.serviceCharge = serviceCharge;
            this.slotNumber = slotNumber;
            GeneralSetup = generalSetup;
            this.amountPerGram = amountPerGram;
            this.discount = discount;
            this.status = status;
            this.monthDifference = monthDifference;
        }
    }
}
