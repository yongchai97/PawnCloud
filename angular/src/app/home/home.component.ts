import { ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import moment from 'moment';
import { AppComponentBase } from '@shared/app-component-base';
import { appModuleAnimation } from '@shared/animations/routerTransition';
import { GeneralSetup, GeneralSetupServiceProxy } from '@shared/service-proxies/service-proxies';

type ExpiryKey = 'bandarayaLicenseExpiryDate' | 'kpktLicenseExpiryDate' | 'kpktPermitIklanExpiryDate' | 'insuranceExpiryDate' | 'pdpaExpiryDate';
type UpdatedKey = 'bandarayaLicenseLastUpdate' | 'kpktLicenseLastUpdate' | 'kpktPermitIklanLastUpdate' | 'insuranceLastUpdate' | 'pdpaLastUpdate';

interface ExpiryCheck {
    label: string;
    dateKey: ExpiryKey;
    updatedKey: UpdatedKey;
    icon: string;
}

interface OutletCard {
    setup: GeneralSetup;
    hasInterestTable: boolean;
    rateTableLoading: boolean;
}

@Component({
    templateUrl: './home.component.html',
    styleUrls: ['./home.component.css'],
    animations: [appModuleAnimation()],
    changeDetection: ChangeDetectionStrategy.OnPush,
    standalone: true,
    imports: [CommonModule],
})
export class HomeComponent extends AppComponentBase implements OnInit {
    outlets: OutletCard[] = [];
    activeOutletIndex = 0;
    loading = true;
    errorMessage = '';
    refreshedAt?: moment.Moment;
    readonly expiryChecks: ExpiryCheck[] = [
        { label: 'Bandaraya licence', dateKey: 'bandarayaLicenseExpiryDate', updatedKey: 'bandarayaLicenseLastUpdate', icon: 'fa-landmark' },
        { label: 'KPKT licence', dateKey: 'kpktLicenseExpiryDate', updatedKey: 'kpktLicenseLastUpdate', icon: 'fa-id-card' },
        { label: 'KPKT advertising permit', dateKey: 'kpktPermitIklanExpiryDate', updatedKey: 'kpktPermitIklanLastUpdate', icon: 'fa-bullhorn' },
        { label: 'Insurance', dateKey: 'insuranceExpiryDate', updatedKey: 'insuranceLastUpdate', icon: 'fa-shield-alt' },
        { label: 'PDPA', dateKey: 'pdpaExpiryDate', updatedKey: 'pdpaLastUpdate', icon: 'fa-user-shield' },
    ];

    constructor(injector: Injector, private setupService: GeneralSetupServiceProxy, private cd: ChangeDetectorRef) {
        super(injector);
    }

    ngOnInit(): void {
        this.loadOutlets();
    }

    loadOutlets(): void {
        this.loading = true;
        this.errorMessage = '';
        this.setupService.getAll().subscribe(
            (setups) => {
                this.outlets = (setups || []).map((setup) => ({ setup, hasInterestTable: false, rateTableLoading: true }));
                this.activeOutletIndex = Math.min(this.activeOutletIndex, Math.max(this.outlets.length - 1, 0));
                this.loading = false;
                this.refreshedAt = moment();
                this.outlets.forEach((outlet) => this.loadInterestTable(outlet));
                this.cd.detectChanges();
            },
            (error) => {
                this.loading = false;
                this.errorMessage = error?.error?.error?.message || error?.error?.message || 'Unable to load outlet readiness.';
                this.cd.detectChanges();
            }
        );
    }

    private loadInterestTable(outlet: OutletCard): void {
        if (!outlet.setup.id) {
            outlet.rateTableLoading = false;
            return;
        }
        this.setupService.getGeneralSetupTable(outlet.setup.id).subscribe(
            (tables) => {
                outlet.hasInterestTable = !!tables?.length;
                outlet.rateTableLoading = false;
                this.cd.detectChanges();
            },
            () => {
                outlet.rateTableLoading = false;
                this.cd.detectChanges();
            }
        );
    }

    nextOutlet(): void {
        if (this.outlets.length > 1) this.activeOutletIndex = (this.activeOutletIndex + 1) % this.outlets.length;
    }

    previousOutlet(): void {
        if (this.outlets.length > 1) this.activeOutletIndex = (this.activeOutletIndex - 1 + this.outlets.length) % this.outlets.length;
    }

    selectOutlet(index: number): void {
        this.activeOutletIndex = index;
    }

    outletName(outlet: OutletCard): string {
        return outlet.setup.outletName || 'Unnamed outlet';
    }

    expiryDate(outlet: OutletCard, check: ExpiryCheck): moment.Moment | undefined {
        return (outlet.setup as any)[check.dateKey] as moment.Moment | undefined;
    }

    lastUpdated(outlet: OutletCard, check: ExpiryCheck): moment.Moment | undefined {
        return (outlet.setup as any)[check.updatedKey] as moment.Moment | undefined;
    }

    daysUntil(date: moment.Moment | undefined): number | undefined {
        if (!date || !date.isValid()) return undefined;
        return date.clone().startOf('day').diff(moment().startOf('day'), 'days');
    }

    expiryState(outlet: OutletCard, check: ExpiryCheck): 'healthy' | 'attention' | 'missing' {
        const days = this.daysUntil(this.expiryDate(outlet, check));
        if (days === undefined) return 'missing';
        return days > 7 ? 'healthy' : 'attention';
    }

    attentionCount(outlet: OutletCard): number {
        return this.expiryChecks.filter((check) => this.expiryState(outlet, check) !== 'healthy').length + (outlet.hasInterestTable ? 0 : 1);
    }

    healthyCount(outlet: OutletCard): number {
        return this.expiryChecks.filter((check) => this.expiryState(outlet, check) === 'healthy').length;
    }

    dateText(date: moment.Moment | undefined): string {
        return date?.isValid() ? date.format('DD MMM YYYY') : 'Not defined';
    }

    updatedText(date: moment.Moment | undefined): string {
        return date?.isValid() ? date.format('DD MMM YYYY, HH:mm') : 'Not recorded';
    }

    expiryMessage(outlet: OutletCard, check: ExpiryCheck): string {
        const days = this.daysUntil(this.expiryDate(outlet, check));
        if (days === undefined) return 'Expiry date not defined';
        if (days < 0) return `${Math.abs(days)} day${Math.abs(days) === 1 ? '' : 's'} overdue`;
        if (days === 0) return 'Expires today';
        return `${days} day${days === 1 ? '' : 's'} remaining`;
    }
}
