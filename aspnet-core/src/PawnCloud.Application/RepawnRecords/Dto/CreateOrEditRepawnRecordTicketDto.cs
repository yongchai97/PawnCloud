using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RepawnRecords.Dto
{
    public class CreateOrEditRepawnRecordTicketDto : EntityDto<int?>
    {
        public int RepawnRecord { get; set; }
        public int PawnTicket { get; set; }
        public int monthDifference { get; set; }
        public CreateOrEditRepawnRecordTicketDto() { }
        public CreateOrEditRepawnRecordTicketDto(int? id, int repawnRecord, int pawnTicket, int monthDifference)
        {
            this.Id = id;
            this.RepawnRecord = repawnRecord;
            this.PawnTicket = pawnTicket;
            this.monthDifference = monthDifference;
        }
    }
}
