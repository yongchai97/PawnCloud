using PawnCloud.PawnTickets.Dto;
using System.Collections.Generic;

namespace PawnCloud.RepawnRecords.Dto
{
    public class RepawnRecordConsolidated
    {
        public CreateOrEditRepawnRecordDto createOrEditRepawnRecordDto { get; set; } = new CreateOrEditRepawnRecordDto();
        public List<CreateOrEditRepawnRecordTicketDto> createOrEditRepawnRecordTicketDtos { get; set; } = new List<CreateOrEditRepawnRecordTicketDto>();
        public List<CreateOrEditPawnTicketDto> createOrEditPawnTicketDtos { get; set; } = new List<CreateOrEditPawnTicketDto>();
    }
}