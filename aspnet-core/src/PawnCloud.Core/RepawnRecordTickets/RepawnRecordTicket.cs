using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;
using PawnCloud.PawnTickets;
using PawnCloud.RepawnRecords;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RepawnRecordTickets
{
    public class RepawnRecordTicket : FullAuditedEntity<int>, IMayHaveTenant
    {
        public virtual int? TenantId { get; set; }
        public virtual int? PawnTicket { get; set; }
        [ForeignKey("PawnTicket")]
        public PawnTicket PawnTicketFk { get; set; }
        public virtual int? RepawnRecord { get; set; }
        [ForeignKey("RepawnRecord")]
        public RepawnRecord RepawnRecordFk { get; set; }
        public int monthDifference { get; set; }

        public RepawnRecordTicket() { }
        public RepawnRecordTicket(int? PawnTicket, int? RepawnRecord, int monthDifference)
        {
            this.PawnTicket = PawnTicket;
            this.RepawnRecord = RepawnRecord;
            this.monthDifference = monthDifference;
        }
    }
}
