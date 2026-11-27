import { NgModule } from '@angular/core';
import { HTTP_INTERCEPTORS } from '@angular/common/http';
import { AbpHttpInterceptor } from 'abp-ng2-module';

import * as ApiServiceProxies from './service-proxies';
import { LookupServiceProxy } from './lookup-service-proxy';
import { CustomerPictureServiceProxy } from './customer-picture-service-proxy';
import { OutletServiceProxy } from './outlet-service-proxy';
import { AuditLogServiceProxy } from './audit-log-service-proxy';

@NgModule({
    providers: [
        ApiServiceProxies.RoleServiceProxy,
        ApiServiceProxies.SessionServiceProxy,
        ApiServiceProxies.TenantServiceProxy,
        ApiServiceProxies.UserServiceProxy,
        ApiServiceProxies.TokenAuthServiceProxy,
        ApiServiceProxies.AccountServiceProxy,
        ApiServiceProxies.ConfigurationServiceProxy,
        ApiServiceProxies.CustomerServiceProxy,
        ApiServiceProxies.CustomerCDDServiceProxy,
        ApiServiceProxies.AuthorizedPeopleServiceProxy,
        ApiServiceProxies.RedeemRecordServiceProxy,
        ApiServiceProxies.RepawnRecordServiceProxy,
        ApiServiceProxies.PawnRequestPermissionServiceProxy,
        ApiServiceProxies.PawnTicketServiceProxy,
        ApiServiceProxies.PawnItemServiceProxy,
        ApiServiceProxies.ItemListingServiceProxy,
        ApiServiceProxies.ItemStatusServiceProxy,
        ApiServiceProxies.LoanServiceProxy,
        ApiServiceProxies.MiscFunctionServiceProxy,
        ApiServiceProxies.BasicCodeServiceProxy,
        ApiServiceProxies.MiscMasterConfigServiceProxy,
        ApiServiceProxies.GoldTypeServiceProxy,
        ApiServiceProxies.CountryServiceProxy,
        ApiServiceProxies.DailyGoldPriceServiceProxy,
        ApiServiceProxies.CustomSeederServiceProxy,
        ApiServiceProxies.GeneralSetupServiceProxy,
        ApiServiceProxies.GlobalBlackListServiceProxy,
        ApiServiceProxies.GlobalBlackListRequestServiceProxy,
        ApiServiceProxies.PrivateBlackListServiceProxy,
        ApiServiceProxies.UserOutletServiceProxy,
        AuditLogServiceProxy,
        OutletServiceProxy,
        LookupServiceProxy,
        CustomerPictureServiceProxy,
        ApiServiceProxies.PawnTicketDocumentServiceProxy,
        ApiServiceProxies.PawnTicketPaymentServiceProxy,
        ApiServiceProxies.RedeemPaymentServiceProxy,
        { provide: HTTP_INTERCEPTORS, useClass: AbpHttpInterceptor, multi: true },
    ],
})
export class ServiceProxyModule {}