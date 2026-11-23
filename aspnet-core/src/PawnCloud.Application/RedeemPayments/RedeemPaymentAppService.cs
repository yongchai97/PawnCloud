using Abp.Domain.Repositories;
using Abp.UI;
using PawnCloud.PawnTicketPayments;
using PawnCloud.PawnTicketPayments.Dto;
using PawnCloud.PawnTickets;
using PawnCloud.RedeemPayments.Dto;
using PawnCloud.RedeemRecords;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RedeemPayments
{
    public class RedeemPaymentAppService : PawnCloudAppServiceBase
    {
        private readonly IRepository<RedeemPayment> _redeemPaymentRepository;
        private readonly IRepository<RedeemRecord, int> _redeemRecordRepository;
        public RedeemPaymentAppService(
                    IRepository<RedeemPayment> redeemPaymentRepository,
                    IRepository<RedeemRecord, int> redeemRecordRepository)
        {
            _redeemPaymentRepository = redeemPaymentRepository;
            _redeemRecordRepository = redeemRecordRepository;
        }
        public async Task<List<RedeemPayment>> GetAll()
        {
            return await _redeemPaymentRepository.GetAllListAsync();
        }
        public async Task<RedeemPayment> GetById(int id)
        {
            return await _redeemPaymentRepository.GetAsync(id);
        }
        public async Task<List<RedeemPayment>> GetByRedeemRecordId(int redeemRecordId)
        {
            return await _redeemPaymentRepository.GetAllListAsync(x => x.RedeemRecord == redeemRecordId);
        }
        public async Task CreateOrEdit(RedeemPaymentDto input)
        {
            if (input.Id == null)
            {
                await CreateAsync(input);
            }
            else
            {
                await UpdateAsync(input);
            }
        }
        public async Task UpdateAsync(RedeemPaymentDto redeemPayment)
        {
            await ValidateAmountAsync(redeemPayment);
            var redeemPaymentChecker = await _redeemPaymentRepository.FirstOrDefaultAsync(x => x.Id == redeemPayment.Id.Value);
            if (redeemPaymentChecker != null)
            {
                redeemPaymentChecker.RedeemRecord = redeemPayment.RedeemRecord;
                redeemPaymentChecker.amount = redeemPayment.amount;
                redeemPaymentChecker.PaymentMethod = redeemPayment.PaymentMethod;

            }
            await _redeemPaymentRepository.UpdateAsync(redeemPaymentChecker);
        }
        public async Task CreateAsync(RedeemPaymentDto redeemPayment)
        {
            await ValidateAmountAsync(redeemPayment);
            await _redeemPaymentRepository.InsertAsync(new RedeemPayment
            {
                RedeemRecord = redeemPayment.RedeemRecord,
                amount = redeemPayment.amount,
                PaymentMethod = redeemPayment.PaymentMethod,
                TenantId = AbpSession.TenantId
            });
        }

        private async Task ValidateAmountAsync(RedeemPaymentDto payment)
        {
            if (!payment.RedeemRecord.HasValue)
                throw new UserFriendlyException("A redeem record is required.");

            if (payment.amount <= 0)
                throw new UserFriendlyException("Payment amount must be greater than zero.");

            var ticket = await _redeemRecordRepository.GetAsync(payment.RedeemRecord.Value);
            var existingTotal = await _redeemPaymentRepository
                .GetAllListAsync(x => x.RedeemRecord == payment.RedeemRecord && (!payment.Id.HasValue || x.Id != payment.Id.Value));

            if (existingTotal.Sum(x => x.amount) + payment.amount > ticket.grandTotal)
                throw new UserFriendlyException("Payment total cannot exceed the redeem record amount.");
        }
        public async Task DeleteAsync(int id)
        {
            await _redeemPaymentRepository.DeleteAsync(id);
        }
    }
}
