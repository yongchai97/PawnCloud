using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using PawnCloud.AuthorizedPeoples;
using PawnCloud.AuthorizedPeoples.Dto;
using PawnCloud.Customers;
using PawnCloud.GeneralSetups;
using PawnCloud.PawnRequestPermissions;
using PawnCloud.PawnTickets;
using PawnCloud.PawnTickets.Dto;
using PawnCloud.RedeemRecords.Dto;
using PawnCloud.RedeemRecordTickets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PawnCloud.RedeemRecords
{
    public class RedeemRecordAppService : ApplicationService
    {
        private readonly IRepository<RedeemRecord> _RedeemRecord;
        private readonly IRepository<RedeemRecordTicket> _RedeemRecordTicket;
        private readonly IRepository<PawnTicket> _PawnTicket;
        private readonly IRepository<Customer> _Customer;
        private readonly IRepository<AuthorizedPeople> _AuthorizedPeople;
        private readonly IRepository<PawnRequestPermission> _PawnRequestPermission;
        private readonly IRepository<GeneralSetupTable> _GeneralSetupTable;

        public RedeemRecordAppService(IRepository<RedeemRecord> RedeemRecord,
            IRepository<RedeemRecordTicket> RedeemRecordTicket, IRepository<PawnTicket> PawnTicket, IRepository<Customer> Customer, 
            IRepository<AuthorizedPeople> AuthorizedPeople, IRepository<PawnRequestPermission> PawnRequestPermission,
            IRepository<GeneralSetupTable> GeneralSetupTable)
        {
            _RedeemRecord = RedeemRecord;
            _RedeemRecordTicket = RedeemRecordTicket;
            _PawnTicket = PawnTicket;
            _Customer = Customer;
            _AuthorizedPeople = AuthorizedPeople;
            _PawnRequestPermission = PawnRequestPermission;
            _GeneralSetupTable = GeneralSetupTable;
        }
        public async Task<List<RedeemRecord>> GetAll()
        {
            var listings = await _RedeemRecord.GetAllListAsync();
            return listings;
        }
        public async Task<RedeemRecord> GetById(int id)
        {
            var listing = await _RedeemRecord.FirstOrDefaultAsync(id);
            return listing;
        }
        public async Task<ReturnStringAndIdDto> CreateOrEdit(CreateOrEditRedeemRecordDto input)
        {

            if (input.Id == null)
            {
                return await Create(input);
            }
            else
            {
                return await Edit(input);
            }
        }
        public async Task Delete(EntityDto input)
        {
            await _RedeemRecordTicket.DeleteAsync(x=>x.RedeemRecord == input.Id);
            await _RedeemRecord.DeleteAsync(input.Id);
        }
        public async Task<List<RedeemRecordTicket>> GetAllRedeemRecordTicket()
        {
            var listings = await _RedeemRecordTicket.GetAllListAsync();
            return listings;
        }
        public async Task<List<RedeemRecordTicket>> GetAllRedeemRecordTicketWithId(int id)
        {
            var listings = await _RedeemRecordTicket.GetAllListAsync(x => x.RedeemRecord == id);
            return listings;
        }
        public async Task CreateRedeemRecordTicket(CreateOrEditRedeemRecordTicketDto input )
        {
            var redeemRecordTicketChecker = await _RedeemRecordTicket.FirstOrDefaultAsync(x=>x.PawnTicket == input.PawnTicket);
            if(redeemRecordTicketChecker != null)
            {
                throw new UserFriendlyException("This Ticket has been redeemed, operation cancelled");
            }
            var pawnTicketChecker = await _PawnTicket.FirstOrDefaultAsync(x => x.Id == input.PawnTicket);
            if (pawnTicketChecker == null)
            {
                throw new UserFriendlyException("Unknown Ticket");
            }
            var requestOnTheTicketChecker = await _PawnRequestPermission.FirstOrDefaultAsync(x => x.TicketNo == pawnTicketChecker.TicketNo && x.approvalStatus == "PENDING");
            if(requestOnTheTicketChecker != null)
            {
                throw new UserFriendlyException("This Ticket has a pending request, operation cancelled. Kindly take actions on the ticket first before proceeding with Redeem");
            }
            var redemptionDate = DateTime.Now;
            var monthDifference = CalculateCompletedMonths(pawnTicketChecker.pledgedDate, redemptionDate);
            pawnTicketChecker.monthDifference = monthDifference;
            pawnTicketChecker.monthlyCustody = await CalculateCustodyAsync(pawnTicketChecker, monthDifference);
            pawnTicketChecker.status = "REDEEMED";
            await _PawnTicket.UpdateAsync(pawnTicketChecker);

            var redeemRecordTicket = new RedeemRecordTicket(input.PawnTicket,input.RedeemRecord, monthDifference);
            redeemRecordTicket.TenantId = AbpSession.TenantId;
            await _RedeemRecordTicket.InsertAsync(redeemRecordTicket);
        }
        public async Task DeleteRedeemRecordTicket(EntityDto input)
        {
            await _RedeemRecordTicket.DeleteAsync(input.Id);
        }
        /*
        public async Task<List<PawnTicket>> GetAuthorizedPawnTickets(CheckIfAuthorized input)
        {
            var authorizedPeople = await _AuthorizedPeople.GetAll().Where(x => x.NRIC == input.NRIC).Select(y=>y.Customer).ToListAsync();
            var anotherCustomerLists = await _Customer.GetAll().Where(x => x.NRIC == input.NRIC || authorizedPeople.Contains(x.Id)).Select(y=>y.Id).ToListAsync();
            var pawnTickets = await _PawnTicket.GetAll().Where(x=> anotherCustomerLists.Contains((int)x.Customer)).ToListAsync();
            var pawnTicketCheckers = pawnTickets.Select(y=>y.Id).ToList();
            var redeemRecordTickets = await _RedeemRecordTicket.GetAll().Where(x=>pawnTicketCheckers.Contains((int)x.PawnTicket)).Select(y=>y.PawnTicket).ToListAsync();
            pawnTickets = pawnTickets.Where(x=>!redeemRecordTickets.Contains(x.Id)).ToList();
            return pawnTickets;

        }
        */
        public async Task<CreateOrEditPawnTicketDto> GetTheRelatedPawnTicketViaTicketNumber(CheckIfAuthorized input)
        {
            //var authorizedPeople = await _AuthorizedPeople.GetAll().Where(x => x.NRIC == input.NRIC).Select(y => y.Customer).ToListAsync();
            //var anotherCustomerLists = await _Customer.GetAll().Where(x => x.NRIC == input.NRIC || authorizedPeople.Contains(x.Id)).Select(y => y.Id).ToListAsync();

            CreateOrEditPawnTicketDto createOrEditPawnTicketDto = new CreateOrEditPawnTicketDto();

            var pawnTicket = await _PawnTicket.FirstOrDefaultAsync(x=>x.TicketNo == input.ticketNumber);
            if(pawnTicket != null)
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
                if(redeemRecordTicketChecker == null)
                {
                    return false;
                }
                return true;
            }
            return false;
        }
        public async Task<RedeemRecordConsolidated> DynamicCalculateGrandTotal(RedeemRecordConsolidated input)
        {
            RedeemRecordConsolidated currentCalculation = input;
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

            currentCalculation.createOrEditRedeemRecordDto.numberOfTickets = currentCalculation.createOrEditPawnTicketDtos.Count();
            currentCalculation.createOrEditRedeemRecordDto.totalAmount = currentCalculation.createOrEditPawnTicketDtos.Sum(x=>x.amount);
            currentCalculation.createOrEditRedeemRecordDto.totalCustody = currentCalculation.createOrEditPawnTicketDtos.Sum(x=>x.monthlyCustody);
            currentCalculation.createOrEditRedeemRecordDto.totalDiscount = currentCalculation.createOrEditPawnTicketDtos.Sum(x => x.discount);
            currentCalculation.createOrEditRedeemRecordDto.grandTotal = currentCalculation.createOrEditPawnTicketDtos.Sum(x => x.amount)
                + currentCalculation.createOrEditPawnTicketDtos.Sum(x => x.monthlyCustody)
                - currentCalculation.createOrEditRedeemRecordDto.totalDiscount;
            foreach(var singlePawnTicket in currentCalculation.createOrEditPawnTicketDtos)
            {
                var pawnTicket = await _PawnTicket.FirstOrDefaultAsync(x=>x.Id == singlePawnTicket.Id);
                if(pawnTicket != null)
                {
                    pawnTicket.discount = singlePawnTicket.discount;
                    await _PawnTicket.UpdateAsync(pawnTicket);
                }
            }
            return currentCalculation;
        }

        private static int CalculateCompletedMonths(DateTime pledgedDate, DateTime redemptionDate)
        {
            var monthDifference = (redemptionDate.Year - pledgedDate.Year) * 12 + redemptionDate.Month - pledgedDate.Month;
            if (redemptionDate.Day < pledgedDate.Day)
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
                var interestRate = GetInterestRate(setupTable, month);
                custody += pawnTicket.amount * interestRate / 100;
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
            var customer = await _Customer.FirstOrDefaultAsync(x=>x.NRIC == input.NRIC);
            if(customer != null)
            {
                return customer.FullName;
            }
            var authorizedPeople = await _AuthorizedPeople.FirstOrDefaultAsync(x=>x.NRIC == input.NRIC);
            if(authorizedPeople != null)
            {
                return authorizedPeople.fullName;
            }
            return "";
        }
        private async Task<ReturnStringAndIdDto> Create(CreateOrEditRedeemRecordDto input)
        {
            var listing = new RedeemRecord(input.redeemedBy,DateTime.Now,input.numberOfTickets,input.totalAmount,
                input.totalCustody,input.grandTotal,input.totalDiscount);
            listing.TenantId = AbpSession.TenantId;
            var listingId = await _RedeemRecord.InsertAndGetIdAsync(listing);
            return new ReturnStringAndIdDto { Id = listingId, message = "Redeem Record Created" };
        }
        private async Task<ReturnStringAndIdDto> Edit(CreateOrEditRedeemRecordDto input)
        {
            var listing = await _RedeemRecord.FirstOrDefaultAsync(x => x.Id == (int)input.Id);
            if (listing != null)
            {


                listing.redeemedBy = input.redeemedBy;
                listing.redeemedDate = input.redeemedDate;
                listing.numberOfTickets = input.numberOfTickets;
                listing.totalAmount = input.totalAmount;
                listing.totalCustody = input.totalCustody;
                listing.grandTotal = input.grandTotal;
                listing.totalDiscount = input.totalDiscount;

                await _RedeemRecord.UpdateAsync(listing);
            }
            return new ReturnStringAndIdDto { Id = listing.Id, message = "Redeem Record Updated" };
        }
    }
}
