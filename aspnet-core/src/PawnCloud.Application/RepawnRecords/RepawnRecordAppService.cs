using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using PawnCloud.AuthorizedPeoples;
using PawnCloud.Customers;
using PawnCloud.GeneralSetups;
using PawnCloud.PawnRequestPermissions;
using PawnCloud.PawnTickets;
using PawnCloud.PawnTickets.Dto;
using PawnCloud.RedeemRecords;
using PawnCloud.RedeemRecords.Dto;
using PawnCloud.RedeemRecordTickets;
using PawnCloud.RepawnRecordPayments;
using PawnCloud.RepawnRecords.Dto;
using PawnCloud.RepawnRecordTickets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RepawnRecords
{
    public class RepawnRecordAppService : ApplicationService
    {
        private readonly IRepository<RepawnRecord> _RepawnRecord;
        private readonly IRepository<RepawnRecordTicket> _RepawnRecordTicket;
        private readonly IRepository<RepawnRecordPayment> _RepawnRecordPayment;

        private readonly IRepository<RedeemRecord> _RedeemRecord;
        private readonly IRepository<PawnTicket> _PawnTicket;
        private readonly IRepository<Customer> _Customer;
        private readonly IRepository<AuthorizedPeople> _AuthorizedPeople;
        private readonly IRepository<RedeemRecordTicket> _RedeemRecordTicket;
        private readonly IRepository<PawnRequestPermission> _PawnRequestPermission;
        private readonly IRepository<GeneralSetupTable> _GeneralSetupTable;

        public RepawnRecordAppService(IRepository<RepawnRecord> RepawnRecord, IRepository<RepawnRecordTicket> RepawnRecordTicket, IRepository<RepawnRecordPayment> RepawnRecordPayment, IRepository<RedeemRecord> RedeemRecord, IRepository<PawnTicket> PawnTicket, IRepository<Customer> Customer,
            IRepository<AuthorizedPeople> AuthorizedPeople, IRepository<RedeemRecordTicket> RedeemRecordTicket, IRepository<PawnRequestPermission> PawnRequestPermission, IRepository<GeneralSetupTable> GeneralSetupTable)
        {
            _RepawnRecord = RepawnRecord;
            _RepawnRecordTicket = RepawnRecordTicket;
            _RepawnRecordPayment = RepawnRecordPayment;
            _RedeemRecord = RedeemRecord;
            _PawnTicket = PawnTicket;
            _Customer = Customer;
            _AuthorizedPeople = AuthorizedPeople;
            _RedeemRecordTicket = RedeemRecordTicket;
            _PawnRequestPermission = PawnRequestPermission;
            _GeneralSetupTable = GeneralSetupTable;
        }
        public async Task<List<RepawnRecord>> GetAll()
        {
            var listings = await _RepawnRecord.GetAllListAsync();
            return listings;
        }
        public async Task<RepawnRecord> GetById(int id)
        {
            var listing = await _RepawnRecord.FirstOrDefaultAsync(id);
            return listing;
        }

        public async Task<ReturnStringAndIdDto> CreateOrEdit(CreateOrEditRepawnRecordDto input)
        {
            return input.Id.HasValue ? await Edit(input) : await Create(input);
        }

        public async Task Delete(EntityDto input)
        {
            await _RepawnRecordPayment.DeleteAsync(x => x.RepawnRecord == input.Id);
            await _RepawnRecordTicket.DeleteAsync(x => x.RepawnRecord == input.Id);
            await _RepawnRecord.DeleteAsync(input.Id);
        }
        public async Task<List<RepawnRecordTicket>> GetAllRepawnRecordTicket()
        {
            var listings = await _RepawnRecordTicket.GetAllListAsync();
            return listings;
        }
        public async Task<List<RepawnRecordTicket>> GetAllRepawnRecordTicketWithId(int id)
        {
            var listings = await _RepawnRecordTicket.GetAllListAsync(x => x.RepawnRecord == id);
            return listings;
        }
        public async Task CreateRepawnRecordTicket(CreateOrEditRepawnRecordTicketDto input)
        {
            var existingRepawn = await _RepawnRecordTicket.FirstOrDefaultAsync(x => x.PawnTicket == input.PawnTicket);
            var existingRedeem = await _RedeemRecordTicket.FirstOrDefaultAsync(x => x.PawnTicket == input.PawnTicket);
            if (existingRepawn != null || existingRedeem != null)
            {
                throw new UserFriendlyException("This Ticket has already been redeemed or repawned, operation cancelled");
            }
            var pawnTicketChecker = await _PawnTicket.FirstOrDefaultAsync(x => x.Id == input.PawnTicket);
            if (pawnTicketChecker == null)
            {
                throw new UserFriendlyException("Unknown Ticket");
            }
            var requestOnTheTicketChecker = await _PawnRequestPermission.FirstOrDefaultAsync(x => x.TicketNo == pawnTicketChecker.TicketNo && x.approvalStatus == "PENDING");
            if (requestOnTheTicketChecker != null)
            {
                throw new UserFriendlyException("This Ticket has a pending request, operation cancelled. Kindly take actions on the ticket first before proceeding with Repawn");
            }
            var monthDifference = CalculateCompletedMonths(pawnTicketChecker.pledgedDate, DateTime.Now);
            pawnTicketChecker.monthDifference = monthDifference;
            pawnTicketChecker.monthlyCustody = await CalculateCustodyAsync(pawnTicketChecker, monthDifference);
            pawnTicketChecker.status = "REPAWNED";
            await _PawnTicket.UpdateAsync(pawnTicketChecker);

            var repawnRecordTicket = new RepawnRecordTicket(input.PawnTicket, input.RepawnRecord, monthDifference);
            repawnRecordTicket.TenantId = AbpSession.TenantId;
            await _RepawnRecordTicket.InsertAsync(repawnRecordTicket);
        }
        public async Task DeleteRepawnRecordTicket(EntityDto input)
        {
            await _RepawnRecordTicket.DeleteAsync(input.Id);
        }
        public async Task<CreateOrEditPawnTicketDto> GetTheRelatedPawnTicketViaTicketNumber(CheckIfAuthorized input)
        {
            CreateOrEditPawnTicketDto createOrEditPawnTicketDto = new CreateOrEditPawnTicketDto();

            var pawnTicket = await _PawnTicket.FirstOrDefaultAsync(x => x.TicketNo == input.ticketNumber);
            if (pawnTicket != null)
            {
                createOrEditPawnTicketDto = new CreateOrEditPawnTicketDto(pawnTicket.Id,
                    pawnTicket.TicketNo, pawnTicket.Customer, pawnTicket.weight,
                    pawnTicket.value, pawnTicket.pledgedDate, pawnTicket.expiryDate, pawnTicket.amount,
                    pawnTicket.monthlyCustody, pawnTicket.serviceCharge, pawnTicket.slotNumber,
                    pawnTicket.GeneralSetup, pawnTicket.amountPerGram, pawnTicket.discount, pawnTicket.status, pawnTicket.monthDifference);
            }
            return createOrEditPawnTicketDto;
        }
        public async Task<bool> CheckIfPawnTicketValidByAuthorizedPeople(CheckIfAuthorized input)
        {
            var authorizedPeople = await _AuthorizedPeople.GetAll().Where(x => x.NRIC == input.NRIC).Select(y => y.Customer).ToListAsync();
            var anotherCustomerLists = await _Customer.GetAll().Where(x => x.NRIC == input.NRIC || authorizedPeople.Contains(x.Id)).Select(y => y.Id).ToListAsync();

            CreateOrEditPawnTicketDto createOrEditPawnTicketDto = new CreateOrEditPawnTicketDto();

            var pawnTicket = await _PawnTicket.FirstOrDefaultAsync(x => x.TicketNo == input.ticketNumber && anotherCustomerLists.Contains((int)x.Customer));
            if (pawnTicket != null)
            {
                return true;
            }
            return false;
        }
        public async Task<bool> CheckIfPawnTicketRedeemed(CheckIfAuthorized input)
        {

            var pawnTicket = await _PawnTicket.FirstOrDefaultAsync(x => x.TicketNo == input.ticketNumber);
            if (pawnTicket != null)
            {
                var redeemRecordTicketChecker = await _RedeemRecordTicket.FirstOrDefaultAsync(x => x.PawnTicket == pawnTicket.Id);
                var repawnRecordTicketChecker = await _RepawnRecordTicket.FirstOrDefaultAsync(x => x.PawnTicket == pawnTicket.Id);
                return redeemRecordTicketChecker != null || repawnRecordTicketChecker != null;
            }
            return false;
        }
        public async Task<RepawnRecordConsolidated> DynamicCalculateGrandTotal(RepawnRecordConsolidated input)
        {
            RepawnRecordConsolidated currentCalculation = input;
            var calculationDate = DateTime.Now;
            foreach (var singlePawnTicket in currentCalculation.createOrEditPawnTicketDtos)
            {
                var pawnTicket = await _PawnTicket.FirstOrDefaultAsync(x => x.Id == singlePawnTicket.Id);
                if (pawnTicket == null)
                {
                    continue;
                }

                singlePawnTicket.monthDifference = CalculateCompletedMonths(pawnTicket.pledgedDate, calculationDate);
                singlePawnTicket.monthlyCustody = await CalculateCustodyAsync(pawnTicket, singlePawnTicket.monthDifference);
            }

            currentCalculation.createOrEditRepawnRecordDto.numberOfTickets = currentCalculation.createOrEditPawnTicketDtos.Count();
            currentCalculation.createOrEditRepawnRecordDto.totalAmount = currentCalculation.createOrEditPawnTicketDtos.Sum(x => x.amount);
            currentCalculation.createOrEditRepawnRecordDto.totalCustody = currentCalculation.createOrEditPawnTicketDtos.Sum(x => x.monthlyCustody);
            currentCalculation.createOrEditRepawnRecordDto.totalServiceCharge = currentCalculation.createOrEditPawnTicketDtos.Sum(x => x.serviceCharge);
            currentCalculation.createOrEditRepawnRecordDto.totalDiscount = currentCalculation.createOrEditPawnTicketDtos.Sum(x => x.discount);
            currentCalculation.createOrEditRepawnRecordDto.grandTotal = currentCalculation.createOrEditRepawnRecordDto.totalCustody
                + currentCalculation.createOrEditRepawnRecordDto.totalServiceCharge
                - currentCalculation.createOrEditRepawnRecordDto.totalDiscount;
            foreach (var singlePawnTicket in currentCalculation.createOrEditPawnTicketDtos)
            {
                var pawnTicket = await _PawnTicket.FirstOrDefaultAsync(x => x.Id == singlePawnTicket.Id);
                if (pawnTicket != null)
                {
                    pawnTicket.discount = singlePawnTicket.discount;
                    pawnTicket.serviceCharge = singlePawnTicket.serviceCharge;
                    await _PawnTicket.UpdateAsync(pawnTicket);
                }
            }
            return currentCalculation;
        }

        private static int CalculateCompletedMonths(DateTime pledgedDate, DateTime repawnDate)
        {
            var monthDifference = (repawnDate.Year - pledgedDate.Year) * 12 + repawnDate.Month - pledgedDate.Month;
            if (repawnDate.Day < pledgedDate.Day)
            {
                monthDifference--;
            }

            return Math.Max(1, monthDifference);
        }

        private async Task<decimal> CalculateCustodyAsync(PawnTicket pawnTicket, int monthDifference)
        {
            var setupTable = await _GeneralSetupTable.GetAll()
                .Where(x => x.GeneralSetup == pawnTicket.GeneralSetup && x.effectiveDate <= pawnTicket.pledgedDate)
                .OrderByDescending(x => x.effectiveDate)
                .FirstOrDefaultAsync();

            decimal custody = 0;
            for (var month = 1; month <= monthDifference; month++)
            {
                custody += pawnTicket.amount * GetInterestRate(setupTable, month) / 100;
            }

            return custody;
        }

        private static decimal GetInterestRate(GeneralSetupTable setupTable, int month)
        {
            decimal interestRate = month switch
            {
                1 => setupTable?.firstMonthInterestRate ?? 0,
                2 => setupTable?.secondMonthInterestRate ?? 0,
                3 => setupTable?.thirdMonthInterestRate ?? 0,
                4 => setupTable?.fourthMonthInterestRate ?? 0,
                5 => setupTable?.fifthMonthInterestRate ?? 0,
                6 => setupTable?.sixthMonthInterestRate ?? 0,
                7 => setupTable?.seventhMonthInterestRate ?? 0,
                8 => setupTable?.eighthMonthInterestRate ?? 0,
                9 => setupTable?.ninthMonthInterestRate ?? 0,
                10 => setupTable?.tenthMonthInterestRate ?? 0,
                11 => setupTable?.eleventhMonthInterestRate ?? 0,
                12 => setupTable?.twelfthMonthInterestRate ?? 0,
                _ => setupTable?.maximumPercentage ?? 0,
            };

            return interestRate > 0 ? interestRate : 2;
        }
        public async Task<string> GetNameOfTheAuthorized(CheckIfAuthorized input)
        {
            var customer = await _Customer.FirstOrDefaultAsync(x => x.NRIC == input.NRIC);
            if (customer != null)
            {
                return customer.FullName;
            }
            var authorizedPeople = await _AuthorizedPeople.FirstOrDefaultAsync(x => x.NRIC == input.NRIC);
            if (authorizedPeople != null)
            {
                return authorizedPeople.fullName;
            }
            return "";
        }
        private async Task<ReturnStringAndIdDto> Create(CreateOrEditRepawnRecordDto input)
        {
            var listing = new RepawnRecord(input.repawnDate == default ? DateTime.Now : input.repawnDate, input.numberOfTickets,
                input.totalAmount, input.totalCustody, input.totalServiceCharge, input.grandTotal);
            listing.TenantId = AbpSession.TenantId;
            var listingId = await _RepawnRecord.InsertAndGetIdAsync(listing);
            return new ReturnStringAndIdDto { Id = listingId, message = "Repawn Record Created" };
        }
        private async Task<ReturnStringAndIdDto> Edit(CreateOrEditRepawnRecordDto input)
        {
            var listing = await _RepawnRecord.FirstOrDefaultAsync(x => x.Id == (int)input.Id);
            if (listing != null)
            {
                listing.repawnDate = input.repawnDate;
                listing.numberOfTickets = input.numberOfTickets;
                listing.totalAmount = input.totalAmount;
                listing.totalCustody = input.totalCustody;
                listing.totalServiceCharge = input.totalServiceCharge;
                listing.grandTotal = input.grandTotal;
                await _RepawnRecord.UpdateAsync(listing);
            }
            return new ReturnStringAndIdDto { Id = listing.Id, message = "Repawn Record Updated" };
        }
    }
}
