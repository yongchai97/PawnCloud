using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using PawnCloud.Authorization;
using PawnCloud.CustomerCDDs;
using PawnCloud.Customers;
using PawnCloud.DailyGoldPrices;
using PawnCloud.GeneralSetups;
using PawnCloud.GoldTypes;
using PawnCloud.ItemListings;
using PawnCloud.ItemStatuses;
using PawnCloud.PawnItems;
using PawnCloud.PawnRequestPermissions;
using PawnCloud.PawnRequestPermissions.Dto;
using PawnCloud.PawnTicketPayments;
using PawnCloud.PawnTickets.Dto;
using PawnCloud.RedeemRecords;
using PawnCloud.RedeemRecords.Dto;
using PawnCloud.RedeemRecordTickets;
using PawnCloud.SharedFunctions;
using PawnCloud.UserOutlets;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PawnCloud.PawnTickets;

[AbpAuthorize(PermissionNames.Pages_PawnTickets)]
public class PawnTicketAppService : ApplicationService, IPawnTicketAppService
{
    private readonly IRepository<PawnTicket, int> _repository;
    private readonly IRepository<PawnItem> _PawnItem;
    private readonly IRepository<ItemListing> _ItemListing;
    private readonly IRepository<ItemStatus> _ItemStatus;
    private readonly IRepository<GeneralSetup> _GeneralSetup;
    private readonly IRepository<GoldType> _GoldType;
    private readonly IRepository<DailyGoldPrice> _DailyGoldPrice;
    private SharedFunction sharedFunction;
    private readonly IRepository<GeneralSetupTable> _GeneralSetupTable;
    private readonly IRepository<CustomerCDD> _CustomerCDD;
    private readonly IRepository<PawnTicketPayment> _PawnTicketPayment;
    private readonly IRepository<PawnTicketDocument> _PawnTicketDocument;
    private readonly IRepository<UserOutlet> _UserOutlet;
    private readonly IRepository<RedeemRecordTicket> _RedeemRecordTicket;
    private readonly IRepository<RedeemRecord> _RedeemRecord;
    private readonly IRepository<PawnRequestPermission> _PawnRequestPermission;

    public PawnTicketAppService(
        IRepository<PawnTicket, int> repository,
        IRepository<PawnItem> pawnItemRepository,
        IRepository<ItemListing> itemListingRepository,
        IRepository<ItemStatus> itemStatusRepository,
        IRepository<GeneralSetup> generalSetupRepository,
        IRepository<GoldType> goldTypeRepository,
        IRepository<DailyGoldPrice> dailyGoldPriceRepository,
        SharedFunction sharedFunction,
        IRepository<GeneralSetupTable> generalSetupTable,
        IRepository<CustomerCDD> customerCDDRepository,
        IRepository<PawnTicketPayment> pawnTicketPaymentRepository,
        IRepository<PawnTicketDocument> pawnTicketDocumentRepository,
        IRepository<UserOutlet> UserOutlet,
        IRepository<RedeemRecordTicket> RedeemRecordTicket,
        IRepository<RedeemRecord> RedeemRecord,
        IRepository<PawnRequestPermission> pawnRequestPermissionRepository)
    {
        _repository = repository;
        _PawnItem = pawnItemRepository;
        _ItemListing = itemListingRepository;
        _ItemStatus = itemStatusRepository;
        _GeneralSetup = generalSetupRepository;
        _GoldType = goldTypeRepository;
        this.sharedFunction = sharedFunction;
        _DailyGoldPrice = dailyGoldPriceRepository;
        _GeneralSetupTable = generalSetupTable;
        _CustomerCDD = customerCDDRepository;
        _PawnTicketPayment = pawnTicketPaymentRepository;
        _PawnRequestPermission = pawnRequestPermissionRepository;
        _RedeemRecordTicket = RedeemRecordTicket;
        _PawnTicketDocument = pawnTicketDocumentRepository;
        _UserOutlet = UserOutlet;
        _RedeemRecord = RedeemRecord;
    }

    public async Task<PagedResultDto<PawnTicketDto>> GetAll(PagedPawnTicketResultRequestDto input)
    {
        var userOutlet = await _UserOutlet.GetAll().Where(x => x.User == AbpSession.UserId).ToListAsync();
        var outletList = userOutlet.Select(y => y.GeneralSetup).ToList();

        var query = _repository.GetAll()
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter),
                p => p.TicketNo.Contains(input.Filter));

        var totalCount = await query.CountAsync();

        var entities = await query.OrderByDescending(p => p.CreationTime).PageBy(input).ToListAsync();
        entities = entities.Where(x=> outletList.Contains(x.GeneralSetup)).ToList();
        var dtos = ObjectMapper.Map<List<PawnTicketDto>>(entities);

        return new PagedResultDto<PawnTicketDto>(totalCount, dtos);
    }

    public async Task<GetPawnTicketForEditOutput> GetViaIdForEdit(EntityDto<int> input)
    {
        var userOutlet = await _UserOutlet.GetAll().Where(x => x.User == AbpSession.UserId).ToListAsync();
        var outletList = userOutlet.Select(y => y.GeneralSetup).ToList();
        var entity = await _repository.GetAsync(input.Id);
        CreateOrEditPawnTicketDto dto = new CreateOrEditPawnTicketDto();

        if (entity != null && outletList.Contains(entity.GeneralSetup)) 
        {
            dto = new CreateOrEditPawnTicketDto(entity.Id, entity.TicketNo, entity.Customer, entity.weight, entity.value,
    entity.pledgedDate, entity.expiryDate, entity.amount, entity.monthlyCustody, entity.serviceCharge,
    entity.slotNumber, entity.GeneralSetup, entity.amountPerGram, entity.discount, entity.status, entity.monthDifference);
        }
        return new GetPawnTicketForEditOutput { PawnTicket = dto };
    }
    public async Task<bool> IsHighRiskCustomer(int? Customer)
    {
        var customerCDD = await _CustomerCDD.FirstOrDefaultAsync(x => x.Customer == Customer);
        if (customerCDD != null)
        {
            if((customerCDD.MOHAMatching == true || customerCDD.UNSCRMatching == true || customerCDD.otherMatching == true
                || customerCDD.noSourceOfFund == true || customerCDD.missingTransactionPurpose == true ||
                customerCDD.mediumRiskCountry == true || customerCDD.highRiskCountry == true || customerCDD.appearInPrivateBlackList == true
                || customerCDD.appearInPublicBlackList == true)
                && customerCDD.approval == false)
            {
                return true;
            }
            else if(customerCDD.approval == true)
            {
                return false;
            }
        }
        return false;
    }
    public async Task<int> CreateOrEdit(CreateOrEditPawnTicketDto input)
    {
        bool isHighRisk = await IsHighRiskCustomer(input.Customer);
        if(isHighRisk)
        {
            return 0;
        }
        if (input.Id > 0)
        {
            //await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_PawnTickets_Edit);
            var entity = await _repository.GetAsync(input.Id.Value);
            if(entity != null)
            {
                //entity.TicketNo = input.TicketNo;
                entity.Customer = input.Customer;
                entity.weight = input.weight;
                entity.value = input.value;
                entity.pledgedDate = input.pledgedDate;
                entity.expiryDate = input.expiryDate;
                entity.amount = input.amount;
                entity.monthlyCustody = input.monthlyCustody;
                entity.serviceCharge = input.serviceCharge;
                entity.slotNumber = input.slotNumber;
                entity.GeneralSetup = input.GeneralSetup;
                entity.amountPerGram = input.amountPerGram;
                entity.discount = input.discount;

                await _repository.UpdateAsync(entity);
            }
            return entity.Id;
        }
        else
        {
            //await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_PawnTickets_Create);
            if (string.IsNullOrWhiteSpace(input.TicketNo))
            {
                var generalSetup = input.GeneralSetup.HasValue
                    ? await _GeneralSetup.FirstOrDefaultAsync(input.GeneralSetup.Value)
                    : null;
                var allTickets = await _repository.GetAll().ToListAsync();
                var allTicketsThisMonth = allTickets.Count(x => x.pledgedDate.Month == input.pledgedDate.Month && x.pledgedDate.Year == input.pledgedDate.Year);
                input.TicketNo = sharedFunction.GenerateAvailableTicketNumber(
                    allTickets.Count,
                    generalSetup,
                    input.pledgedDate,
                    input.TicketNo,
                    allTicketsThisMonth,
                    allTickets.Select(x => x.TicketNo));
                if (string.IsNullOrWhiteSpace(input.TicketNo))
                {
                    return 0;
                }
            }
            if (await _repository.GetAll().AnyAsync(x => x.TicketNo == input.TicketNo))
            {
                return 0;
            }
            var entity = new PawnTicket(input.TicketNo, input.Customer, input.weight, input.value,
    input.pledgedDate, input.expiryDate, input.amount, input.monthlyCustody, input.serviceCharge,
    input.slotNumber, input.GeneralSetup, input.amountPerGram, input.discount,"",0);
            entity.TenantId = AbpSession.TenantId;
            await _repository.InsertAndGetIdAsync(entity);
            return entity.Id;
        }
    }
    public async Task<string> BackdoorEditTicketNumber(CreateOrEditPawnTicketDto input, string newTicketNumber, string reason)
    {
        var entity = await _repository.GetAsync(input.Id.Value);
        if(entity == null)
        {
            return "Error: Pawn Ticket Not Found";
        }
        var correspondingRequestPermission = await _PawnRequestPermission.FirstOrDefaultAsync(x => x.TicketNo == 
        entity.TicketNo && x.request == "EDIT" && x.newTicketNo == newTicketNumber && x.approvalStatus != "REJECTED");
        if (correspondingRequestPermission == null)
        {
            var newRequestPermission = new CreateOrEditPawnRequestPermissionDto
            {
                TicketNo = entity.TicketNo,
                Customer = entity.Customer,
                request = "EDIT",
                approvalStatus = "PENDING",
                requestedBy = (int)AbpSession.UserId,
                approvedBy = null,
                newTicketNo = newTicketNumber,
                reason = reason
            };
            await GeneratePawnRequestPermission(newRequestPermission);
            return "This Operation requires approval,a request has been generated out for you. Kindly check the approval requests or consult managers with the necessary permissions.";
        }
        else
        {
            if (correspondingRequestPermission.approvalStatus == "APPROVED")
            {
                entity.TicketNo = newTicketNumber;
                await _repository.UpdateAsync(entity);
                return "Pawn Ticket Number Updated Successfully";
            }
            else
            {
                return "This Operation requires approval. Kindly check the approval requests or consult managers with the necessary permissions.";
            }
        }
    }
    public async Task<string> Delete(EntityDto<int> input, string reason)
    {
        var pawnticket = await _repository.FirstOrDefaultAsync(input.Id);
        if(pawnticket == null)
        {
            return "Error: Pawn Ticket Not Found";

        }
        var correspondingRequestPermission = await _PawnRequestPermission.FirstOrDefaultAsync(x => x.TicketNo == pawnticket.TicketNo && x.request == "DELETE");
        if(correspondingRequestPermission == null)
        {
            var newRequestPermission = new CreateOrEditPawnRequestPermissionDto
            {
                TicketNo = pawnticket.TicketNo,
                Customer = pawnticket.Customer,
                request = "DELETE",
                approvalStatus = "PENDING",
                requestedBy = (int)AbpSession.UserId,
                approvedBy = null,
                newTicketNo = null,
                reason = reason
            };
            await GeneratePawnRequestPermission(newRequestPermission);
            return "This operation required approval, a request has been generated out for you. Kindly check the approval requests.or consult managers with the necessary permissions.";
        }
        else
        {
            switch(correspondingRequestPermission.approvalStatus)
            {
                case "APPROVED":
                    await _PawnTicketDocument.DeleteAsync(x => x.PawnTicket == input.Id);
                    await _PawnTicketPayment.DeleteAsync(x => x.PawnTicket == input.Id);
                    await _PawnItem.DeleteAsync(x => x.PawnTicket == input.Id);
                    await _repository.DeleteAsync(input.Id);
                    return "Pawn Ticket Deleted Successfully";
                    break;
                default:
                    return "Error: This operation required approval, Kindly check the approval requests.or consult managers with the necessary permissions.";
                    break;
            }

        }
    }

    public async Task<ListResultDto<PawnTicketLookupDto>> GetPawnTicketsForLookup()
    {
        var userOutlet = await _UserOutlet.GetAll().Where(x => x.User == AbpSession.UserId).ToListAsync();
        var outletList = userOutlet.Select(y => y.GeneralSetup).ToList();
        var tickets = await _repository.GetAllListAsync();
        var lookup = tickets
            .Where(x=> outletList.Contains(x.GeneralSetup))
            .OrderByDescending(p => p.CreationTime)
            .Select(p => new PawnTicketLookupDto
            {
                Id = p.Id,
                DisplayName = p.TicketNo 
            })
            .ToList();
        return new ListResultDto<PawnTicketLookupDto>(lookup);
    }

    public async Task<string> CreateTicketAndPawnItem(CreatePawnTicketWithItemsDto input)
    {
        if(input.Ticket == null)
        {
            return "Error: Unknown Ticket Input";
        }
        if(input.Ticket.GeneralSetup == null)
        {
            return "Error: Missing General Setup";
        }
        bool isHighRisk = await IsHighRiskCustomer(input.Ticket.Customer);
        if (isHighRisk)
        {
            return "Error: High Risk Profile Customer Without Approval, Kindly Seek Approval Before Proceeding.";
        }
        var generalSetup = await _GeneralSetup.FirstOrDefaultAsync(x=>x.Id == input.Ticket.GeneralSetup);
        var dailyGoldPrices = await _DailyGoldPrice.GetAll().Where(x => x.effectiveDate <= input.Ticket.pledgedDate)
            .OrderByDescending(x => x.effectiveDate).FirstOrDefaultAsync();
        var correspondingRequestPermission = await _PawnRequestPermission.GetAll().Where(x => x.TicketNo == input.Ticket.TicketNo).ToListAsync();
        if (generalSetup != null && dailyGoldPrices != null)
        {
            if (input.Ticket.amount / input.Ticket.weight > dailyGoldPrices.inputPrice * generalSetup.maximumAllowedPercentage / 100)
            {
                var existingRequest = correspondingRequestPermission.FirstOrDefault(x => x.request == "EXCEEDLIMIT");
                if(existingRequest != null)
                {
                    switch(existingRequest.approvalStatus)
                    {
                        case "PENDING":
                            return "Error: The amount per weight exceeds the maximum allowed percentage of the daily gold price. Approval request is still pending.";
                        case "REJECTED":
                            return "Error: The amount per weight exceeds the maximum allowed percentage of the daily gold price. Approval request has been rejected.";
                        case "APPROVED":
                            break;
                    }
                }
                else
                {
                    CreateOrEditPawnRequestPermissionDto requestPermissionDto = new CreateOrEditPawnRequestPermissionDto
                    {
                        TicketNo = input.Ticket.TicketNo,
                        Customer = input.Ticket.Customer,
                        request = "EXCEEDLIMIT",
                        approvalStatus = "PENDING",
                        requestedBy = (int)AbpSession.UserId,
                        approvedBy = null,
                        newTicketNo = null,
                        reason = "The amount per weight exceeds the maximum allowed percentage of the daily gold price."
                    };
                    await GeneratePawnRequestPermission(requestPermissionDto);
                }
            }
        }
        if (input.Ticket.Id == null)
        {
            if(string.IsNullOrEmpty(input.Ticket.TicketNo))
            {
                var allTickets = await _repository.GetAll().ToListAsync();
                var allTicketsThisMonth = allTickets.Where(x => x.pledgedDate.Month == input.Ticket.pledgedDate.Month && x.pledgedDate.Year == input.Ticket.pledgedDate.Year).ToList();
                var ticketNumber = sharedFunction.GenerateAvailableTicketNumber(
                    allTickets.Count,
                    generalSetup,
                    input.Ticket.pledgedDate,
                    input.Ticket.TicketNo,
                    allTicketsThisMonth.Count,
                    allTickets.Select(x => x.TicketNo));
                if (string.IsNullOrWhiteSpace(ticketNumber))
                {
                    return "Error: Unable to generate a unique pawn ticket number from the current ticket-number setup.";
                }
                input.Ticket.TicketNo = ticketNumber;
            }
        }
        var duplicateTicketNumber = await _repository.GetAll()
            .AnyAsync(x => x.TicketNo == input.Ticket.TicketNo && x.Id != input.Ticket.Id);
        if (duplicateTicketNumber)
        {
            return "Error: The pawn ticket number is already in use.";
        }
        var editingExistingTicket = input.Ticket.Id != null;
        PawnTicket ticket;
        if (input.Ticket.Id != null)
        {
            ticket = await _repository.GetAsync(input.Ticket.Id.Value);
            if(ticket!=null)
            {
                ticket.TicketNo = input.Ticket.TicketNo;
                ticket.Customer = input.Ticket.Customer;
                ticket.weight = input.Ticket.weight;
                ticket.value = input.Ticket.value;
                ticket.pledgedDate = input.Ticket.pledgedDate;
                ticket.expiryDate = input.Ticket.expiryDate;
                ticket.amount = input.Ticket.amount;
                ticket.monthlyCustody = input.Ticket.monthlyCustody;
                ticket.serviceCharge = input.Ticket.serviceCharge;
                ticket.slotNumber = input.Ticket.slotNumber;
                ticket.GeneralSetup = input.Ticket.GeneralSetup;
                ticket.amountPerGram = input.Ticket.amountPerGram;
                ticket.discount = input.Ticket.discount;
                await _repository.UpdateAsync(ticket);
            }
        }
        else
        {
            var allTickets = await _repository.GetAll().ToListAsync();
            ticket = new PawnTicket(input.Ticket.TicketNo, input.Ticket.Customer, input.Ticket.weight, 
                input.Ticket.value, input.Ticket.pledgedDate, input.Ticket.expiryDate, 
                input.Ticket.amount, input.Ticket.monthlyCustody, input.Ticket.serviceCharge,
                input.Ticket.slotNumber, input.Ticket.GeneralSetup, input.Ticket.amountPerGram, input.Ticket.discount,"",0);
            ticket.TenantId = AbpSession.TenantId;
            input.Ticket.Id = await _repository.InsertAndGetIdAsync(ticket);
        }

        if (editingExistingTicket)
        {
            await _PawnItem.DeleteAsync(item => item.PawnTicket == ticket.Id);
        }

        foreach (var itemDto in input.Items)
        {
            var item = new PawnItem(itemDto.pawnItemNumber,itemDto.quantity, input.Ticket.Id, itemDto.ItemListing,
                itemDto.ItemStatus,itemDto.description,itemDto.GoldType,itemDto.weight,itemDto.length,itemDto.brand,
                itemDto.IncludedItem,itemDto.includedItemWeight,itemDto.includedItemValue);
            item.PawnTicket = ticket.Id;
            item.TenantId = AbpSession.TenantId;
            await _PawnItem.InsertAsync(item);
        }
        return "Pawn Ticket and Items created successfully";
    }
    public async Task<CreateOrEditPawnTicketDto> DynamicCalculate(CreatePawnTicketWithItemsDto input)
    {
        if (input.Ticket == null)
        {
            return null;
        }
        if(input.Ticket.GeneralSetup == null)
        {
            return null;
        }
        var generalSetup = await _GeneralSetup.FirstOrDefaultAsync(x=>x.Id == input.Ticket.GeneralSetup);
        var allDailyGoldPrices = await _DailyGoldPrice.GetAll().Where(x=>x.effectiveDate <= input.Ticket.pledgedDate).ToListAsync();
        input.Ticket.weight = 0;
        input.Ticket.value = 0;
        input.Ticket.serviceCharge = generalSetup == null ? (decimal)0.5 : generalSetup.serviceCharge;
        foreach (var itemDto in input.Items)
        {
            var currentGoldPrice = allDailyGoldPrices
                .Where(x => x.GoldType == itemDto.GoldType)
                .OrderByDescending(x => x.effectiveDate)
                .FirstOrDefault();
            // Example calculation: Adjust weight based on gold type
            if (currentGoldPrice != null)
            {
                decimal temporaryValue = itemDto.weight * currentGoldPrice.price;
                input.Ticket.value += temporaryValue;
                input.Ticket.weight += itemDto.weight;
            }
        }
        input.Ticket.expiryDate = input.Ticket.pledgedDate.AddMonths(generalSetup == null ? 6 : generalSetup.monthsBetweenPledgeAndExpiry);
        input.Ticket.amountPerGram = input.Ticket.weight == 0 ? 0 : input.Ticket.amount / input.Ticket.weight;
        if (generalSetup != null)
        {
            var currentGeneralSetupTable = await _GeneralSetupTable.GetAll().Where(x => x.GeneralSetup == generalSetup.Id
            && x.effectiveDate <= input.Ticket.pledgedDate).OrderByDescending(x => x.effectiveDate).FirstOrDefaultAsync();
            if(currentGeneralSetupTable != null)
            {
                input.Ticket.monthlyCustody = input.Ticket.amount * currentGeneralSetupTable.firstMonthInterestRate / 100;
            }
        }
        return input.Ticket;
    }
    public async Task<List<PawnTicketWithRedeemStatusDto>> GetAllTicketsForCustomer(int? customerId)
    {
        List<PawnTicketWithRedeemStatusDto> result = new List<PawnTicketWithRedeemStatusDto>(); 
        var tickets = await _repository.GetAll().Where(x => x.Customer == customerId).ToListAsync();
        var ticketIds = tickets.Select(x => x.Id).ToList();
        var pawnItems = await _PawnItem.GetAll().Where(x => x.PawnTicket.HasValue && ticketIds.Contains(x.PawnTicket.Value)).ToListAsync();
        var itemListingIds = pawnItems.Where(x => x.ItemListing.HasValue).Select(x => x.ItemListing.Value).Distinct().ToList();
        var itemStatusIds = pawnItems.Where(x => x.ItemStatus.HasValue).Select(x => x.ItemStatus.Value).Distinct().ToList();
        var goldTypeIds = pawnItems.Where(x => x.GoldType.HasValue).Select(x => x.GoldType.Value).Distinct().ToList();
        var itemListings = await _ItemListing.GetAll().Where(x => itemListingIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var itemStatuses = await _ItemStatus.GetAll().Where(x => itemStatusIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var goldTypes = await _GoldType.GetAll().Where(x => goldTypeIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var pawnItemsByTicket = pawnItems.GroupBy(x => x.PawnTicket.Value).ToDictionary(x => x.Key, x => x.ToList());
        var allRedeemRecords = await _RedeemRecord.GetAll().ToListAsync();
        var allRedeemRecordTickets = await _RedeemRecordTicket.GetAll().ToListAsync();
        foreach (var ticket in tickets)
        {
            var redeemRecordTicket = allRedeemRecordTickets.FirstOrDefault(x => x.PawnTicket == ticket.Id);
            RedeemRecord redeemRecord = null;
            if (redeemRecordTicket != null)
            {
                redeemRecord = allRedeemRecords.FirstOrDefault(x => x.Id == redeemRecordTicket.RedeemRecord);
            }
            var ticketDto = new PawnTicketWithRedeemStatusDto(ticket.Id, ticket.TicketNo, ticket.Customer, ticket.weight, ticket.value,
                ticket.pledgedDate, ticket.expiryDate, ticket.amount, ticket.monthlyCustody, ticket.serviceCharge,
                ticket.slotNumber, ticket.GeneralSetup, ticket.amountPerGram, ticket.discount, ticket.status, ticket.monthDifference);
            if (redeemRecord != null)
            {
                var redeemRecordDto = new CreateOrEditRedeemRecordDto(redeemRecord.Id, redeemRecord.redeemedBy, redeemRecord.redeemedDate,
                    redeemRecord.numberOfTickets, redeemRecord.totalAmount, redeemRecord.totalCustody,
                     redeemRecord.grandTotal, redeemRecord.totalDiscount);
                var redeemRecordTicketDto = new RedeemRecordTicketDto
                {
                    PawnTicket = redeemRecordTicket.PawnTicket,
                    RedeemRecord = redeemRecordTicket.RedeemRecord
                };
                ticketDto.CreateOrEditRedeemRecordDto = redeemRecordDto;
                ticketDto.RedeemRecordTicketDto = redeemRecordTicketDto;
            }
            if (pawnItemsByTicket.TryGetValue(ticket.Id, out var ticketItems))
            {
                ticketDto.PawnItems = ticketItems.Select(item => new CustomerPawnItemDto
                {
                    Id = item.Id,
                    PawnItemNumber = item.pawnItemNumber,
                    Quantity = item.quantity,
                    ItemListing = item.ItemListing,
                    ItemListingDescription = item.ItemListing.HasValue && itemListings.TryGetValue(item.ItemListing.Value, out var listing) ? listing.description : null,
                    ItemStatus = item.ItemStatus,
                    ItemStatusDescription = item.ItemStatus.HasValue && itemStatuses.TryGetValue(item.ItemStatus.Value, out var status) ? status.description : null,
                    Description = item.description,
                    GoldType = item.GoldType,
                    GoldTypePurity = item.GoldType.HasValue && goldTypes.TryGetValue(item.GoldType.Value, out var goldType) ? goldType.purity : null,
                    Weight = item.weight,
                    Length = item.length,
                    Brand = item.brand
                }).ToList();
            }
            result.Add(ticketDto);
        }
        return result;
    }
    private async Task GeneratePawnRequestPermission(CreateOrEditPawnRequestPermissionDto input)
    {
        var pawnRequestPermission = new PawnRequestPermission(input.TicketNo, input.Customer, input.request, "PENDING",
            input.requestedBy, null, input.newTicketNo, input.reason);
        pawnRequestPermission.TenantId = AbpSession.TenantId;
        await _PawnRequestPermission.InsertAsync(pawnRequestPermission);
    }
}