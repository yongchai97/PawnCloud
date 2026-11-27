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
    PawnTicketServiceProxy,
    RepawnRecord,
    RepawnRecordServiceProxy,
} from '@shared/service-proxies/service-proxies';
import { AbpModalFooterComponent } from '@shared/components/modal/abp-modal-footer.component';
import { AbpModalHeaderComponent } from '@shared/components/modal/abp-modal-header.component';
import { AbpValidationSummaryComponent } from '@shared/components/validation/abp-validation.summary.component';
import { InputTextModule } from 'primeng/inputtext';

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
    nameLoading = false;
    ticketNumber = '';
    compareTicketNumber = '';
    ticketLoading = false;
    calculating = false;
    saving = false;
    loading = false;
    viewRecord?: RepawnRecord;
    viewRows: RepawnTicketRow[] = [];
    viewLoading = false;
    private nameRequestId = 0;
    private calculationRequestId = 0;
    @ViewChild('editor') editor!: TemplateRef<any>;
    @ViewChild('details') details!: TemplateRef<any>;

    constructor(
        injector: Injector,
        private repawnRecordService: RepawnRecordServiceProxy,
        private customerService: CustomerServiceProxy,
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
        this.loadRepawnRecords();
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
        this.viewLoading = true;
        this.modal.show(this.details, { class: 'modal-xl redeem-record-modal' });
        this.repawnRecordService.getById(record.id).subscribe(
            (storedRecord) => {
                this.viewRecord = storedRecord || record;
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
        this.nameLoading = false;
        this.ticketNumber = '';
        this.compareTicketNumber = '';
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
    }

    onRepawnedByChange(value: string): void {
        const nric = (value || '').trim();
        this.authorizedName = '';
        this.rows = [];
        this.ticketNumber = '';
        this.compareTicketNumber = '';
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
                this.repawnRecord = result?.createOrEditRepawnRecordDto || this.repawnRecord;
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
