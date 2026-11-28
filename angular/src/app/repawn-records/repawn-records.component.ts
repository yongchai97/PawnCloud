import { ChangeDetectorRef, Component, Injector, TemplateRef, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BsModalService } from 'ngx-bootstrap/modal';
import moment from 'moment';
import { appModuleAnimation } from '@shared/animations/routerTransition';
import { AppComponentBase } from '@shared/app-component-base';
import {
    AuthorizedPeopleServiceProxy,
    CheckIfAuthorized,
    CreateOrEditCustomerDto,
    CreateOrEditPawnTicketDto,
    CreateOrEditRepawnRecordTicketDto,
    CustomerServiceProxy,
    PawnItem,
    PawnItemServiceProxy,
    PawnTicketWithRedeemStatusDto,
    PawnTicketServiceProxy,
    RepawnRecord,
    RepawnRecordServiceProxy,
} from '@shared/service-proxies/service-proxies';
import { AbpModalFooterComponent } from '@shared/components/modal/abp-modal-footer.component';
import { AbpModalHeaderComponent } from '@shared/components/modal/abp-modal-header.component';
import { AbpValidationSummaryComponent } from '@shared/components/validation/abp-validation.summary.component';
import { InputTextModule } from 'primeng/inputtext';
import { LookupServiceProxy } from '@shared/service-proxies/lookup-service-proxy';
import { RepawnRecordPayment, RepawnRecordPaymentService } from '@shared/service-proxies/repawn-record-payment.service';

interface RepawnTicketRow {
    ticket: CreateOrEditPawnTicketDto;
    customer?: CreateOrEditCustomerDto;
    items: PawnItem[];
    expanded: boolean;
    itemsLoaded: boolean;
    itemsLoading: boolean;
    repawned: boolean;
}

class RepawnRecordInput {
    id?: number;
    repawnDate?: moment.Moment;
    numberOfTickets = 0;
    totalAmount = 0;
    totalCustody = 0;
    totalServiceCharge = 0;
    totalDiscount = 0;
    grandTotal = 0;
    repawnedBy?: string;
    payments: RepawnRecordPayment[] = [];
}

@Component({
    templateUrl: './repawn-records.component.html',
    animations: [appModuleAnimation()],
    standalone: true,
    styles: [`
        .repawn-ticket-value {
            max-width: 110px;
            min-width: 90px;
        }
    `],
    imports: [CommonModule, FormsModule, AbpModalFooterComponent, AbpModalHeaderComponent, AbpValidationSummaryComponent, InputTextModule],
})
export class RepawnRecordsComponent extends AppComponentBase {
    repawnRecords: RepawnRecord[] = [];
    rows: RepawnTicketRow[] = [];
    repawnRecord = new RepawnRecordInput();
    authorizedName = '';
    identifiedCustomerId?: number;
    nameLoading = false;
    ticketNumber = '';
    compareTicketNumber = '';
    availableTickets: PawnTicketWithRedeemStatusDto[] = [];
    get selectableTickets(): PawnTicketWithRedeemStatusDto[] {
        const selectedTicketNumbers = new Set(this.rows.map((row) => row.ticket.ticketNo));
        return this.availableTickets.filter((ticket) => !selectedTicketNumbers.has(ticket.ticketNo));
    }
    ticketOptionsLoading = false;
    ticketLoading = false;
    calculating = false;
    saving = false;
    loading = false;
    viewRecord?: RepawnRecord;
    viewRows: RepawnTicketRow[] = [];
    viewLoading = false;
    viewPayments: RepawnRecordPayment[] = [];
    viewPaymentsLoading = false;
    paymentMethods: { id: number; label: string }[] = [];
    newPaymentAmount = 0;
    newPaymentMethod?: number;
    private nameRequestId = 0;
    private calculationRequestId = 0;
    @ViewChild('editor') editor!: TemplateRef<any>;
    @ViewChild('details') details!: TemplateRef<any>;

    constructor(
        injector: Injector,
        private repawnRecordService: RepawnRecordServiceProxy,
        private customerService: CustomerServiceProxy,
        private lookupService: LookupServiceProxy,
        private repawnRecordPaymentService: RepawnRecordPaymentService,
        private authorizedPeopleService: AuthorizedPeopleServiceProxy,
        private pawnItemService: PawnItemServiceProxy,
        private pawnTicketService: PawnTicketServiceProxy,
        private modal: BsModalService,
        private cd: ChangeDetectorRef
    ) {
        super(injector);
        this.resetCreateForm();
    }

    ngOnInit(): void {
        this.loadPaymentMethods();
        this.loadRepawnRecords();
    }

    private loadPaymentMethods(): void {
        this.lookupService.getMiscMasterConfigs().subscribe((result) => {
            const paymentCategory = (result.items || []).find((category) => category.displayName?.toUpperCase().includes('PAYMENT METHOD'));
            if (!paymentCategory) return;
            this.lookupService.getBasicCodesByCategory(paymentCategory.id).subscribe((codes) => {
                this.paymentMethods = (codes.items || []).map((code) => ({ id: code.id, label: code.displayName || '' }));
                this.cd.detectChanges();
            });
        });
    }

    loadRepawnRecords(): void {
        this.loading = true;
        this.repawnRecordService.getAll().subscribe(
            (records) => {
                this.repawnRecords = (records || []).sort((left, right) => (right.repawnDate?.valueOf() || 0) - (left.repawnDate?.valueOf() || 0));
                this.loading = false;
                this.cd.detectChanges();
            },
            (error) => {
                this.loading = false;
                this.notify.error(this.errorMessage(error, 'Unable to load repawn records.'));
                this.cd.detectChanges();
            }
        );
    }

    openCreate(): void {
        if (this.loading || this.saving) return;
        this.resetCreateForm();
        this.modal.show(this.editor, { class: 'modal-xl redeem-record-modal' });
    }

    openView(record: RepawnRecord): void {
        if (!record.id) return;
        this.viewRecord = record;
        this.viewRows = [];
        this.viewPayments = [];
        this.viewPaymentsLoading = true;
        this.viewLoading = true;
        this.modal.show(this.details, { class: 'modal-xl redeem-record-modal' });
        this.repawnRecordService.getById(record.id).subscribe(
            (storedRecord) => {
                this.viewRecord = storedRecord || record;
                this.loadViewPayments(this.viewRecord.id);
                this.repawnRecordService.getAllRepawnRecordTicketWithId(record.id).subscribe(
                    (links) => this.loadViewTickets(links || [], 0),
                    (error) => this.finishViewError(error, 'Unable to load repawn record tickets.')
                );
            },
            (error) => this.finishViewError(error, 'Unable to load the repawn record.')
        );
    }

    private finishViewError(error: any, message: string): void {
        this.viewLoading = false;
        this.notify.error(this.errorMessage(error, message));
        this.cd.detectChanges();
    }

    private loadViewTickets(links: any[], index: number): void {
        if (index >= links.length) {
            this.viewLoading = false;
            this.cd.detectChanges();
            return;
        }

        const ticketId = links[index].pawnTicket;
        if (!ticketId) {
            this.loadViewTickets(links, index + 1);
            return;
        }

        this.pawnTicketService.getViaIdForEdit(ticketId).subscribe(
            (result) => {
                if (result?.pawnTicket) {
                    const row: RepawnTicketRow = {
                        ticket: result.pawnTicket,
                        items: [],
                        expanded: false,
                        itemsLoaded: false,
                        itemsLoading: false,
                        repawned: true,
                    };
                    this.viewRows = [...this.viewRows, row];
                    this.loadCustomer(row);
                }
                this.loadViewTickets(links, index + 1);
            },
            (error) => {
                this.notify.error(this.errorMessage(error, 'Unable to load a repawned pawn ticket.'));
                this.loadViewTickets(links, index + 1);
            }
        );
    }

    private resetCreateForm(): void {
        this.rows = [];
        this.authorizedName = '';
        this.identifiedCustomerId = undefined;
        this.nameLoading = false;
        this.ticketNumber = '';
        this.compareTicketNumber = '';
        this.availableTickets = [];
        this.ticketOptionsLoading = false;
        this.ticketLoading = false;
        this.calculating = false;
        this.repawnRecord = new RepawnRecordInput();
        this.repawnRecord.repawnDate = moment();
        this.repawnRecord.numberOfTickets = 0;
        this.repawnRecord.totalAmount = 0;
        this.repawnRecord.totalCustody = 0;
        this.repawnRecord.totalServiceCharge = 0;
        this.repawnRecord.totalDiscount = 0;
        this.repawnRecord.grandTotal = 0;
        this.repawnRecord.payments = [];
        this.newPaymentAmount = 0;
        this.newPaymentMethod = undefined;
    }

    private loadViewPayments(repawnRecordId?: number): void {
        if (!repawnRecordId) {
            this.viewPayments = [];
            this.viewPaymentsLoading = false;
            return;
        }
        this.repawnRecordPaymentService.getByRepawnRecordId(repawnRecordId).subscribe(
            (payments) => {
                this.viewPayments = payments || [];
                this.viewPaymentsLoading = false;
                this.cd.detectChanges();
            },
            (error) => {
                this.viewPaymentsLoading = false;
                this.notify.error(this.errorMessage(error, 'Unable to load Repawn payments.'));
                this.cd.detectChanges();
            }
        );
    }

    private currencyCents(value: number | undefined): number {
        return Math.round((Number(value) || 0) * 100);
    }

    private paymentTotalCents(): number {
        return this.repawnRecord.payments.reduce((total, payment) => total + this.currencyCents(payment.amount), 0);
    }

    paymentTotal(): number {
        return this.paymentTotalCents() / 100;
    }

    paymentRemaining(): number {
        return Math.max(0, (this.currencyCents(this.repawnRecord.grandTotal) - this.paymentTotalCents()) / 100);
    }

    viewPaymentTotal(): number {
        return this.viewPayments.reduce((total, payment) => total + (Number(payment.amount) || 0), 0);
    }

    paymentMethodName(id: number | undefined): string {
        return this.paymentMethods.find((method) => method.id === id)?.label || '';
    }

    addRepawnPayment(): void {
        const amountCents = this.currencyCents(this.newPaymentAmount);
        if (amountCents <= 0) {
            this.notify.warn('Enter a payment amount greater than zero.');
            return;
        }
        const remainingCents = this.currencyCents(this.repawnRecord.grandTotal) - this.paymentTotalCents();
        if (amountCents > remainingCents) {
            this.notify.error('Payment total cannot exceed the Repawn grand total.');
            return;
        }
        this.repawnRecord.payments.push({ amount: amountCents / 100, paymentMethod: this.newPaymentMethod });
        this.newPaymentAmount = 0;
        this.newPaymentMethod = undefined;
        this.cd.detectChanges();
    }

    removeRepawnPayment(payment: RepawnRecordPayment): void {
        this.repawnRecord.payments = this.repawnRecord.payments.filter((candidate) => candidate !== payment);
        this.cd.detectChanges();
    }

    paymentsMatchGrandTotal(): boolean {
        return this.paymentTotalCents() === this.currencyCents(this.repawnRecord.grandTotal);
    }

    onRepawnedByChange(value: string): void {
        const nric = (value || '').trim();
        this.repawnRecord.repawnedBy = value;
        this.authorizedName = '';
        this.identifiedCustomerId = undefined;
        this.rows = [];
        this.ticketNumber = '';
        this.compareTicketNumber = '';
        this.availableTickets = [];
        this.ticketOptionsLoading = false;
        const requestId = ++this.nameRequestId;
        this.calculationRequestId += 1;
        this.calculating = false;
        if (!nric) {
            this.nameLoading = false;
            this.resetTotals();
            return;
        }

        this.nameLoading = true;
        this.repawnRecordService.getNameOfTheAuthorized(nric, undefined).subscribe(
            (name) => {
                if (requestId !== this.nameRequestId || this.repawnRecord.repawnDate === undefined) return;
                this.authorizedName = (name || '').trim();
                this.nameLoading = false;
                this.resetTotals();
                this.resolveIdentifiedCustomer(nric, requestId);
                this.cd.detectChanges();
            },
            (error) => {
                if (requestId !== this.nameRequestId) return;
                this.nameLoading = false;
                this.notify.error(this.errorMessage(error, 'Unable to verify the authorized person.'));
                this.cd.detectChanges();
            }
        );
    }

    private resolveIdentifiedCustomer(nric: string, requestId: number): void {
        this.lookupService.getCustomersForLookup(nric).subscribe(
            (result) => {
                if (requestId !== this.nameRequestId || this.repawnRecord.repawnedBy?.trim() !== nric) return;
                const directCustomer = (result.items || []).find((customer) => customer.nric?.trim().toLowerCase() === nric.toLowerCase());
                if (directCustomer?.id) {
                    this.identifiedCustomerId = directCustomer.id;
                    this.loadAvailableTickets(directCustomer.id, requestId);
                    this.cd.detectChanges();
                    return;
                }

                this.authorizedPeopleService.getAll().subscribe((people) => {
                    if (requestId !== this.nameRequestId || this.repawnRecord.repawnedBy?.trim() !== nric) return;
                    const authorizedPerson = (people || []).find((person) => person.nric?.trim().toLowerCase() === nric.toLowerCase());
                    this.identifiedCustomerId = authorizedPerson?.customer;
                    if (this.identifiedCustomerId) this.loadAvailableTickets(this.identifiedCustomerId, requestId);
                    this.cd.detectChanges();
                });
            },
            () => undefined
        );
    }

    private loadAvailableTickets(customerId: number, requestId: number): void {
        this.ticketOptionsLoading = true;
        this.pawnTicketService.getAllTicketsForCustomer(customerId).subscribe(
            (tickets) => {
                if (requestId !== this.nameRequestId) return;
                this.availableTickets = (tickets || [])
                    .filter((ticket) => {
                        const status = (ticket.status || '').trim().toUpperCase();
                        return !!ticket.ticketNo && status !== 'REDEEMED' && status !== 'REPAWNED' && !ticket.redeemRecordTicketDto;
                    })
                    .sort((left, right) => (left.ticketNo || '').localeCompare(right.ticketNo || '', undefined, { numeric: true }));
                this.ticketOptionsLoading = false;
                this.cd.detectChanges();
            },
            (error) => {
                if (requestId !== this.nameRequestId) return;
                this.ticketOptionsLoading = false;
                this.notify.error(this.errorMessage(error, 'Unable to load available pawn tickets.'));
                this.cd.detectChanges();
            }
        );
    }

    verifyTicket(): void {
        const nric = this.repawnRecord.repawnedBy?.trim() || '';
        const ticketNumber = this.ticketNumber.trim();
        const compareTicketNumber = this.compareTicketNumber.trim();
        if (!this.authorizedName || !nric || !ticketNumber || ticketNumber !== compareTicketNumber) {
            this.notify.warn('Enter the same pawn ticket number in both fields.');
            return;
        }
        if (this.rows.some((row) => row.ticket.ticketNo === ticketNumber)) {
            this.notify.warn('This pawn ticket has already been added.');
            return;
        }

        this.ticketLoading = true;
        const input = new CheckIfAuthorized({ nric, ticketNumber });
        this.repawnRecordService.checkIfPawnTicketValidByAuthorizedPeople(input).subscribe(
            (valid) => {
                if (!valid) {
                    this.ticketLoading = false;
                    this.notify.error('This pawn ticket is not linked to the repawned-by customer or an authorized person.');
                    this.cd.detectChanges();
                    return;
                }
                this.repawnRecordService.getTheRelatedPawnTicketViaTicketNumber(nric, ticketNumber).subscribe(
                    (ticket) => this.finishTicketLookup(input, ticket),
                    (error) => this.finishTicketError(error, 'Unable to load the pawn ticket.')
                );
            },
            (error) => this.finishTicketError(error, 'Unable to validate the pawn ticket.')
        );
    }

    private finishTicketLookup(input: CheckIfAuthorized, ticket: CreateOrEditPawnTicketDto): void {
        if (!ticket?.id) {
            this.finishTicketError(null, 'The pawn ticket could not be found.');
            return;
        }
        this.repawnRecordService.checkIfPawnTicketRedeemed(input).subscribe(
            (repawned) => {
                const row: RepawnTicketRow = {
                    ticket,
                    items: [],
                    expanded: false,
                    itemsLoaded: false,
                    itemsLoading: false,
                    repawned: !!repawned,
                };
                this.rows = [...this.rows, row];
                this.ticketNumber = '';
                this.compareTicketNumber = '';
                this.ticketLoading = false;
                this.loadCustomer(row);
                if (!row.repawned) this.recalculate();
                else this.notify.warn('This pawn ticket has already been redeemed or repawned and will not be included.');
                this.cd.detectChanges();
            },
            (error) => this.finishTicketError(error, 'Unable to check the pawn ticket status.')
        );
    }

    private finishTicketError(error: any, fallback: string): void {
        this.ticketLoading = false;
        this.notify.error(this.errorMessage(error, fallback));
        this.cd.detectChanges();
    }

    private loadCustomer(row: RepawnTicketRow): void {
        if (!row.ticket.customer) return;
        this.customerService.getViaIdForEdit(row.ticket.customer).subscribe(
            (result) => {
                row.customer = result?.customer;
                this.cd.detectChanges();
            },
            (error) => this.notify.error(this.errorMessage(error, 'Unable to load the pawn ticket customer.'))
        );
    }

    toggleItems(row: RepawnTicketRow): void {
        row.expanded = !row.expanded;
        if (!row.expanded || row.itemsLoaded || !row.ticket.id) return;
        row.itemsLoading = true;
        this.pawnItemService.getAllViaPawnTicketId(row.ticket.id).subscribe(
            (items) => {
                row.items = items || [];
                row.itemsLoaded = true;
                row.itemsLoading = false;
                this.cd.detectChanges();
            },
            (error) => {
                row.itemsLoading = false;
                this.notify.error(this.errorMessage(error, 'Unable to load pawn items.'));
                this.cd.detectChanges();
            }
        );
    }

    removeTicket(row: RepawnTicketRow): void {
        this.rows = this.rows.filter((candidate) => candidate !== row);
        this.recalculate();
    }

    onTicketValueChange(): void {
        this.recalculate();
    }

    private recalculate(): void {
        const requestId = ++this.calculationRequestId;
        const activeRows = this.rows.filter((row) => !row.repawned && !!row.ticket.id);
        if (!activeRows.length) {
            this.calculating = false;
            this.resetTotals();
            return;
        }

        this.calculating = true;
        const consolidated = {
            createOrEditRepawnRecordDto: this.repawnRecord,
            createOrEditRepawnRecordTicketDtos: [],
            createOrEditPawnTicketDtos: activeRows.map((row) => row.ticket),
        };
        this.repawnRecordService.dynamicCalculateGrandTotal(consolidated as any).subscribe(
            (result: any) => {
                if (requestId !== this.calculationRequestId) return;
                const repawnedBy = this.repawnRecord.repawnedBy;
                const payments = this.repawnRecord.payments;
                this.repawnRecord = result?.createOrEditRepawnRecordDto || this.repawnRecord;
                this.repawnRecord.repawnedBy = repawnedBy;
                this.repawnRecord.payments = payments;
                (result?.createOrEditPawnTicketDtos || []).forEach((ticket) => {
                    const row = this.rows.find((candidate) => candidate.ticket.id === ticket.id);
                    if (row) row.ticket = ticket;
                });
                this.calculating = false;
                this.cd.detectChanges();
            },
            (error) => {
                if (requestId !== this.calculationRequestId) return;
                this.calculating = false;
                this.notify.error(this.errorMessage(error, 'Unable to calculate the repawn total.'));
                this.cd.detectChanges();
            }
        );
    }

    save(): void {
        const activeRows = this.rows.filter((row) => !row.repawned && !!row.ticket.id);
        if (!this.authorizedName || !activeRows.length || this.calculating || this.ticketLoading) {
            this.notify.warn('Verify at least one eligible pawn ticket before saving.');
            return;
        }
        if (!this.paymentsMatchGrandTotal()) {
            this.notify.warn('Repawn payment total must exactly match the grand total before saving.');
            return;
        }

        this.saving = true;
        this.repawnRecordService.createOrEdit(this.repawnRecord as any).subscribe(
            (result) => {
                if (!result?.id) {
                    this.saving = false;
                    this.notify.error(result?.message || 'The repawn record was not created.');
                    this.cd.detectChanges();
                    return;
                }
                this.createTicketLinks(result.id, activeRows, 0, result.message);
            },
            (error) => {
                this.saving = false;
                this.notify.error(this.errorMessage(error, 'Unable to save the repawn record.'));
                this.cd.detectChanges();
            }
        );
    }

    private createTicketLinks(recordId: number, rows: RepawnTicketRow[], index: number, message?: string): void {
        if (index >= rows.length) {
            this.saving = false;
            this.notify.info(message || 'Repawn record saved.');
            this.modal.hide();
            this.loadRepawnRecords();
            return;
        }

        const ticket = rows[index].ticket;
        this.repawnRecordService.createRepawnRecordTicket(new CreateOrEditRepawnRecordTicketDto({
            id: undefined,
            repawnRecord: recordId,
            pawnTicket: ticket.id!,
            monthDifference: ticket.monthDifference,
        })).subscribe(
            () => this.createTicketLinks(recordId, rows, index + 1, message),
            (error) => {
                this.saving = false;
                this.notify.error(this.errorMessage(error, 'The repawn record was saved, but a ticket link could not be created.'));
                this.cd.detectChanges();
            }
        );
    }

    deleteRecord(record: RepawnRecord): void {
        if (!record.id || !confirm(`Delete repawn record ${record.id}?`)) return;
        this.repawnRecordService.delete(record.id).subscribe(
            () => {
                this.notify.info('Repawn record deleted.');
                this.loadRepawnRecords();
            },
            (error) => this.notify.error(this.errorMessage(error, 'Unable to delete the repawn record.'))
        );
    }

    itemListingName(row: PawnItem): string {
        return row.itemListingFk?.description || row.description || '-';
    }

    hasEligibleRows(): boolean {
        return this.rows.some((row) => !row.repawned);
    }

    viewDiscountTotal(): number {
        return this.viewRows.reduce((total, row) => total + (Number(row.ticket.discount) || 0), 0);
    }

    private resetTotals(): void {
        this.repawnRecord.numberOfTickets = 0;
        this.repawnRecord.totalAmount = 0;
        this.repawnRecord.totalCustody = 0;
        this.repawnRecord.totalServiceCharge = 0;
        this.repawnRecord.totalDiscount = 0;
        this.repawnRecord.grandTotal = 0;
    }

    private errorMessage(error: any, fallback: string): string {
        return error?.error?.error?.message || error?.error?.message || error?.message || fallback;
    }
}
