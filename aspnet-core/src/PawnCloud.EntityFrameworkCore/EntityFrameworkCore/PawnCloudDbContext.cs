using Abp.Zero.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PawnCloud.Authorization.Roles;
using PawnCloud.Authorization.Users;
using PawnCloud.AuthorizedPeoples;
using PawnCloud.BasicCodes;
using PawnCloud.Countries;
using PawnCloud.CustomerCDDs;
using PawnCloud.CustomerPictures;
using PawnCloud.Customers;
using PawnCloud.DailyGoldPrices;
using PawnCloud.GeneralSetups;
using PawnCloud.GlobalBlackLists;
using PawnCloud.GoldTypes;
using PawnCloud.ItemListings;
using PawnCloud.ItemStatuses;
using PawnCloud.MiscMasterConfigs;
using PawnCloud.MultiTenancy;
using PawnCloud.PawnItems;
using PawnCloud.PawnRequestPermissions;
using PawnCloud.PawnTicketPayments;
using PawnCloud.PawnTickets;
using PawnCloud.PrivateBlackLists;
using PawnCloud.RedeemPayments;
using PawnCloud.RedeemRecords;
using PawnCloud.RedeemRecordTickets;
using PawnCloud.RepawnRecordPayments;
using PawnCloud.RepawnRecords;
using PawnCloud.RepawnRecordTickets;
using PawnCloud.UserOutlets;

namespace PawnCloud.EntityFrameworkCore;

public class PawnCloudDbContext : AbpZeroDbContext<Tenant, Role, User, PawnCloudDbContext>
{
    /* Define a DbSet for each entity of the application */
    public virtual DbSet<Customer> Customers { get; set; }
    public virtual DbSet<PawnCloud.PawnTickets.PawnTicket> PawnTickets { get; set; }
    public virtual DbSet<PawnCloud.Loans.Loan> Loans { get; set; }
    public virtual DbSet<GoldType> GoldTypes { get; set; }
    public virtual DbSet<DailyGoldPrice> DailyGoldPrices { get; set; }
    public virtual DbSet<MiscMasterConfig> MiscMasterConfigs { get; set; }
    public virtual DbSet<BasicCode> BasicCodes { get; set; }
    public virtual DbSet<ItemStatus> ItemStatuses { get; set; }
    public virtual DbSet<ItemListing> ItemListings { get; set; }
    public virtual DbSet<Country> Countries { get; set; }
    public virtual DbSet<PawnItem> PawnItems { get; set; }
    public virtual DbSet<GeneralSetup> GeneralSetups { get; set; }
    public virtual DbSet<CustomerPicture> CustomerPictures { get; set; }
    public virtual DbSet<CustomerOutlet> CustomerOutlets { get; set; }
    public virtual DbSet<PawnTicketPayment> PawnTicketPayments { get; set; }
    public virtual DbSet<PawnTicketDocument> PawnTicketDocuments { get; set; }
    public virtual DbSet<GeneralSetupTable> GeneralSetupTables { get; set; }
    public virtual DbSet<CustomerCDD> CustomerCDDs { get; set; }
    public virtual DbSet<PrivateBlackList> PrivateBlackLists { get; set; }
    public virtual DbSet<GlobalBlackList> GlobalBlackLists { get; set; }
    public virtual DbSet<GlobalBlackListRequest> GlobalBlackListRequests { get; set; }
    public virtual DbSet<UserOutlet> UserOutlets { get; set; }
    public virtual DbSet<AuthorizedPeople> AuthorizedPeoples { get; set; }
    public virtual DbSet<RedeemRecord> RedeemRecords { get; set; }
    public virtual DbSet<RedeemRecordTicket> RedeemRecordTickets { get; set; }
    public virtual DbSet<PawnRequestPermission> PawnRequestPermissions { get; set; }
    public virtual DbSet<RedeemPayment> RedeemPayments { get; set; }
    public virtual DbSet<RepawnRecord> RepawnRecords { get; set; }
    public virtual DbSet<RepawnRecordPayment> RepawnRecordPayments { get; set; }
    public virtual DbSet<RepawnRecordTicket> RepawnRecordTickets { get; set; }

    public PawnCloudDbContext(DbContextOptions<PawnCloudDbContext> options)
        : base(options)
    {
    }
}
