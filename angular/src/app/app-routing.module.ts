import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { AppRouteGuard } from '@shared/auth/auth-route-guard';
import { AppComponent } from './app.component';
import { CountriesComponent } from './admin/countries/countries.component';
import { GeneralSetupComponent } from './admin/general-setup/general-setup.component';

@NgModule({
    imports: [
        RouterModule.forChild([
            {
                path: '',
                component: AppComponent,
                children: [
                    {
                        path: '',
                        redirectTo: 'home',
                        pathMatch: 'full',
                    },
                    {
                        path: 'home',
                        loadChildren: () => import('./home/home.module').then((m) => m.HomeModule),
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'customers',
                        loadChildren: () => import('./customers/customers.module').then((m) => m.CustomersModule),
                        data: { permission: 'Pages.Customers' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'private-blacklists',
                        loadComponent: () => import('./blacklists/blacklists.component').then((m) => m.BlacklistsComponent),
                        data: { permission: 'Pages.PrivateBlackLists', blacklistType: 'private' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'global-blacklist-requests',
                        loadComponent: () => import('./blacklists/blacklists.component').then((m) => m.BlacklistsComponent),
                        data: { permission: 'Pages.GlobalBlackListRequests', blacklistType: 'requests' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'global-blacklists',
                        loadComponent: () => import('./blacklists/blacklists.component').then((m) => m.BlacklistsComponent),
                        data: { permission: 'Pages.GlobalBlackLists', blacklistType: 'global' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'users',
                        loadChildren: () => import('./users/users.module').then((m) => m.UsersModule),
                        data: { permission: 'Pages.Users' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'roles',
                        loadChildren: () => import('./roles/roles.module').then((m) => m.RolesModule),
                        data: { permission: 'Pages.Roles' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'tenants',
                        loadChildren: () => import('./tenants/tenants.module').then((m) => m.TenantsModule),
                        data: { permission: 'Pages.Tenants' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'pawn-tickets',
                        loadChildren: () => import('./pawn-tickets/pawn-tickets.module').then((m) => m.PawnTicketsModule),
                        data: { permission: 'Pages.PawnTickets' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'redeem-records',
                        loadChildren: () => import('./redeem-records/redeem-records.module').then((m) => m.RedeemRecordsModule),
                        data: { permission: 'Pages.PawnTickets' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'repawn-records',
                        loadChildren: () => import('./repawn-records/repawn-records.module').then((m) => m.RepawnRecordsModule),
                        data: { permission: 'Pages.PawnTickets' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'basic-codes',
                        loadChildren: () => import('./basic-codes/basic-codes.module').then((m) => m.BasicCodesModule),
                        data: { permission: 'Pages.BasicCodes' },
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'outlet',
                        component: GeneralSetupComponent,
                        canActivate: [AppRouteGuard],
                    },
                    {
                        path: 'admin',
                        children: [
                            {
                                path: 'countries',
                                component: CountriesComponent,
                                canActivate: [AppRouteGuard],
                            },
                            {
                                path: 'outlet',
                                redirectTo: '../outlet',
                                pathMatch: 'full',
                            },
                            {
                                path: 'general-setup',
                                redirectTo: 'outlet',
                                pathMatch: 'full',
                            },
                            {
                                path: 'gold-price-entry',
                                loadChildren: () => import('./admin/gold-price-entry/gold-price-entry.module').then((m) => m.GoldPriceEntryModule),
                                canActivate: [AppRouteGuard],
                            },
                            {
                                path: 'gold-types',
                                loadChildren: () => import('./admin/gold-types/gold-types.module').then((m) => m.GoldTypesModule),
                                canActivate: [AppRouteGuard],
                            },
                            {
                                path: 'item-statuses',
                                loadComponent: () => import('./admin/item-statuses/item-statuses.component').then((m) => m.ItemStatusesComponent),
                                canActivate: [AppRouteGuard],
                            },
                            {
                                path: 'item-listings',
                                loadComponent: () => import('./admin/item-listings/item-listings.component').then((m) => m.ItemListingsComponent),
                                canActivate: [AppRouteGuard],
                            },
                            {
                                path: 'seeder',
                                loadChildren: () => import('./admin/seeder/seeder.module').then((m) => m.SeederModule),
                                canActivate: [AppRouteGuard],
                            },
                            {
                                path: 'audit-logs',
                                loadComponent: () => import('./admin/audit-logs/audit-logs.component').then((m) => m.AuditLogsComponent),
                                data: { permission: 'Pages.AuditLogs' },
                                canActivate: [AppRouteGuard],
                            },
                        ],
                    },
                    {
                        path: 'update-password',
                        loadChildren: () => import('./users/users.module').then((m) => m.UsersModule),
                        canActivate: [AppRouteGuard],
                    },
                ],
            },
        ]),
    ],
    exports: [RouterModule],
})
export class AppRoutingModule {}