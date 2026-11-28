using Abp.Application.Services.Dto;

namespace PawnCloud.RepawnRecordPayments.Dto;

public class RepawnRecordPaymentDto : EntityDto<int?>
{
    public virtual int? RepawnRecord { get; set; }
    public decimal amount { get; set; }
    public virtual int? PaymentMethod { get; set; }
}