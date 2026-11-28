import { Component, ChangeDetectorRef, Injector, TemplateRef, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs/operators';
import { BsModalRef, BsModalService } from 'ngx-bootstrap/modal';
import { appModuleAnimation } from '@shared/animations/routerTransition';
import { AppComponentBase } from '@shared/app-component-base';
import { LocalizePipe } from '@shared/pipes/localize.pipe';
import { LookupServiceProxy, CustomerLookupDto, PawnTicketLookupDto } from '@shared/service-proxies/lookup-service-proxy';
import { OutletServiceProxy } from '@shared/service-proxies/outlet-service-proxy';
import {
    BasicCodeLookupDto, Country, CountryServiceProxy, CreateOrEditCustomerDto, CreateOrEditCustomerCDDDto, CreateOrEditPawnItemDto, CreateOrEditPawnTicketDto,
    FileParameter, GeneralSetup, PawnTicketDocument, PawnTicketDocumentServiceProxy, PawnTicketPayment, PawnTicketPaymentDto,
    CustomerServiceProxy,
    CreatePawnTicketWithItemsDto,
    GoldType, GoldTypeServiceProxy, ItemListing, ItemListingServiceProxy, ItemStatus,
    ItemStatusServiceProxy, PawnItemServiceProxy, PawnRequestPermission, PawnRequestPermissionServiceProxy, CreateOrEditPawnRequestPermissionDto,
    PawnTicketDto, PawnTicketPaymentServiceProxy, PawnTicketServiceProxy, CustomerCDDServiceProxy, UserDto, UserServiceProxy,
} from '@shared/service-proxies/service-proxies';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { DropdownModule } from 'primeng/dropdown';
import { MultiSelectModule } from 'primeng/multiselect';
import { TabsModule } from 'ngx-bootstrap/tabs';

@Component({
    templateUrl: './pawn-tickets.component.html',
    animations: [appModuleAnimation()],
    standalone: true,
    imports: [CommonModule, FormsModule, LocalizePipe, ButtonModule, InputTextModule, InputNumberModule, DropdownModule, MultiSelectModule, TabsModule],
})
export class PawnTicketsComponent extends AppComponentBase {
    tickets: PawnTicketDto[] = [];
    permissionRequests: PawnRequestPermission[] = [];
    permissionRequestsLoading = false;
    permissionFilter = '';
    permissionStatusFilter = '';
    permissionSortField: 'ticketNo' | 'approvalStatus' = 'ticketNo';
    permissionSortDirection: 'asc' | 'desc' = 'asc';
    permissionActionId?: number;
    ticketNumberActionLoading = false;
    private userNames = new Map<number, string>();

    outlets: GeneralSetup[] = [];

    documents: PawnTicketDocument[] = [];

    documentUrls = new Map<number, string>();

    uploadingDocument = false;
    payments: PawnTicketPayment[] = [];
    paymentMethods: { id: number; label: string }[] = [];
    paymentModeOptions: BasicCodeLookupDto[] = [];
    deliveryChannelOptions: BasicCodeLookupDto[] = [];
    newPaymentAmount = 0;
    newPaymentMethod?: number;
    customers: CustomerLookupDto[] = [];
    customerLookup = new Map<number, CustomerLookupDto>();
    selectedCustomer?: CreateOrEditCustomerDto;
    customerCDD = new CreateOrEditCustomerCDDDto();
    loadingCustomerCDD = false;
    countryNames = new Map<number, string>();
    ticketOptions: PawnTicketLookupDto[] = [];
    itemListings: ItemListing[] = [];
    itemStatuses: ItemStatus[] = [];
    goldTypes: GoldType[] = [];
    itemListingOptions: { id: number; label: string }[] = [];
    itemStatusOptions: { id: number; label: string }[] = [];
    goldTypeOptions: { id: number; label: string }[] = [];
    includedItems: BasicCodeLookupDto[] = [];
    customerFilter = '';
    selectedTicketId?: number;
    ticket = new CreateOrEditPawnTicketDto();
    items: CreateOrEditPawnItemDto[] = [];
    includedItemSelections: number[][] = [];
    saving = false;
    checkingCustomerRisk = false;
    calculating = false;
    pageLoading = true;
    ticketsLoading = false;
    private pendingInitialLoads = 9;
    private customerRiskRequestId = 0;
    private readonly highRiskCustomerMessage = 'High risk profile customer without approval or customer with missing CDD detected, operation cancelled';
    private readonly ticketSaveSuccessMessage = 'Pawn Ticket and Items created successfully';
    private readonly ticketDeleteSuccessMessage = 'Pawn Ticket Deleted Successfully';
    @ViewChild('editor') editor!: TemplateRef<any>;

    constructor(
        injector: Injector,
        private lookup: LookupServiceProxy,
        private customerService: CustomerServiceProxy,
        private customerCDDService: CustomerCDDServiceProxy,
        private countryService: CountryServiceProxy,
        private ticketService: PawnTicketServiceProxy,
        private permissionService: PawnRequestPermissionServiceProxy,
        private userService: UserServiceProxy,
        private listingService: ItemListingServiceProxy,
        private statusService: ItemStatusServiceProxy,
        private goldService: GoldTypeServiceProxy,
        private pawnItemService: PawnItemServiceProxy,
        private outletService: OutletServiceProxy,
        private documentService: PawnTicketDocumentServiceProxy,
        private paymentService: PawnTicketPaymentServiceProxy,
        private modal: BsModalService,
        private cd: ChangeDetectorRef
    ) {
        super(injector);
        this.resetForm();
    }

    ngOnInit(): void {
        this.loadTickets();

        this.outletService.getAll().pipe(finalize(() => this.completeInitialLoad())).subscribe((outlets) => {
            this.outlets = (outlets || []).filter((outlet) => !!outlet.id && !!outlet.outletName);
            this.cd.detectChanges();
        });
        this.loadCustomers();
        this.countryService.getAllViaYear(new Date().getFullYear()).pipe(finalize(() => this.completeInitialLoad())).subscribe((countries: Country[]) => {
            (countries || []).forEach((country) => this.countryNames.set(country.id, country.countryName));
            this.cd.detectChanges();
        });
        this.listingService.getAll().pipe(finalize(() => this.completeInitialLoad())).subscribe((items) => {
            this.itemListings = items || [];
            this.itemListingOptions = this.itemListings.map((item) => ({ id: item.id, label: [item.code, item.description].filter(Boolean).join(' - ') }));
            this.items.forEach((item) => this.updateItemDescription(item));
        });
        this.statusService.getAll().pipe(finalize(() => this.completeInitialLoad())).subscribe((items) => {
            this.itemStatuses = items || [];
            this.itemStatusOptions = this.itemStatuses.map((item) => ({ id: item.id, label: [item.code, item.description].filter(Boolean).join(' - ') }));
            this.items.forEach((item) => this.updateItemDescription(item));
        });
        this.goldService.getAll().pipe(finalize(() => this.completeInitialLoad())).subscribe((items) => {
            this.goldTypes = items || [];
            this.goldTypeOptions = this.goldTypes.map((item) => ({ id: item.id, label: [item.purity, item.description].filter(Boolean).join(' - ') }));
        });
        this.lookup.getMiscMasterConfigs().subscribe((result) => {
            const includedItemCategory = (result.items || []).find((category) => category.displayName?.toUpperCase() === 'INCLUDED ITEM');
            if (includedItemCategory) {
                this.lookup.getBasicCodesByCategory(includedItemCategory.id).pipe(finalize(() => this.completeInitialLoad())).subscribe((codes) => {
                    this.includedItems = codes.items || [];
                    this.cd.detectChanges();
                });
            } else {
                this.completeInitialLoad();
            }
            const paymentCategory = (result.items || []).find((category) => category.displayName?.toUpperCase().includes('PAYMENT METHOD'));
            if (paymentCategory) {
                this.lookup.getBasicCodesByCategory(paymentCategory.id).subscribe((codes) => {
                    this.paymentModeOptions = codes.items || [];
                    this.paymentMethods = this.paymentModeOptions.map((code) => ({ id: code.id, label: code.displayName || '' }));
                    this.cd.detectChanges();
                });
            }
            const deliveryChannelCategory = (result.items || []).find((category) => category.displayName?.toUpperCase() === 'DELIVERY CHANNEL');
            if (deliveryChannelCategory) {
                this.lookup.getBasicCodesByCategory(deliveryChannelCategory.id).subscribe((codes) => {
                    this.deliveryChannelOptions = codes.items || [];
                    this.cd.detectChanges();
                });
            }
        });
    }

    private completeInitialLoad(): void {
        if (!this.pageLoading) return;
        this.pendingInitialLoads -= 1;
        if (this.pendingInitialLoads <= 0) {
            this.pageLoading = false;
            this.cd.detectChanges();
        }
    }

    loadTickets(): void {
        this.ticketsLoading = true;
        let pendingTicketRequests = 2;
        const completeTicketRefresh = () => {
            pendingTicketRequests -= 1;
            if (pendingTicketRequests <= 0) {
                this.ticketsLoading = false;
                this.cd.detectChanges();
            }
        };
        this.lookup.getPawnTicketsForLookup().pipe(finalize(() => {
            this.completeInitialLoad();
            completeTicketRefresh();
        })).subscribe((result) => (this.ticketOptions = result.items || []));
        this.ticketService.getAll('', 'CreationTime DESC', 0, 1000).pipe(finalize(() => {
            this.completeInitialLoad();
            completeTicketRefresh();
        })).subscribe((result) => (this.tickets = result.items || []));
    }

    private refreshPawnTicketPage(): void {
        this.loadTickets();
        this.loadPermissionRequests();
    }

    loadPermissionRequests(): void {
        if (this.permissionRequestsLoading) return;
        this.permissionRequestsLoading = true;
        this.permissionService.getAllPawnRequestPermissions().pipe(finalize(() => {
            this.permissionRequestsLoading = false;
            this.cd.detectChanges();
        })).subscribe({
            next: (requests) => {
                this.permissionRequests = requests || [];
                this.loadPermissionUsers();
            },
            error: (error) => this.notify.error(this.errorMessage(error, 'Unable to load pawn request permissions.')),
        });
    }

    private loadPermissionUsers(): void {
        this.userService.getAll(undefined, undefined, 'UserName ASC', 0, 1000).subscribe({
            next: (result) => {
                this.userNames.clear();
                (result.items || []).forEach((user: UserDto) => this.userNames.set(user.id, user.userName));
                this.cd.detectChanges();
            },
            error: () => undefined,
        });
    }

    private errorMessage(error: any, fallback: string): string {
        return error?.error?.error?.message || error?.error?.message || error?.message || fallback;
    }

    get filteredPermissionRequests(): PawnRequestPermission[] {
        const filter = this.permissionFilter.trim().toLowerCase();
        const status = this.permissionStatusFilter.trim().toUpperCase();
        return this.permissionRequests
            .filter((request) => {
                const matchesFilter = !filter || [request.ticketNo, request.request, request.newTicketNo]
                    .some((value) => (value || '').toLowerCase().includes(filter));
                const matchesStatus = !status || this.permissionStatus(request) === status;
                return matchesFilter && matchesStatus;
            })
            .sort((left, right) => {
                const leftValue = this.permissionSortField === 'ticketNo' ? left.ticketNo || '' : this.permissionStatus(left);
                const rightValue = this.permissionSortField === 'ticketNo' ? right.ticketNo || '' : this.permissionStatus(right);
                const comparison = this.permissionSortField === 'ticketNo'
                    ? leftValue.localeCompare(rightValue, undefined, { numeric: true, sensitivity: 'base' })
                    : leftValue.localeCompare(rightValue, undefined, { sensitivity: 'base' });
                return this.permissionSortDirection === 'asc' ? comparison : -comparison;
            });
    }

    sortPermissionRequests(field: 'ticketNo' | 'approvalStatus'): void {
        if (this.permissionSortField === field) {
            this.permissionSortDirection = this.permissionSortDirection === 'asc' ? 'desc' : 'asc';
        } else {
            this.permissionSortField = field;
            this.permissionSortDirection = 'asc';
        }
    }

    permissionStatus(request: PawnRequestPermission): string {
        return (request.approvalStatus || '').toUpperCase();
    }

    approvedByName(userId: number | undefined): string {
        return userId ? this.userNames.get(userId) || `User #${userId}` : '-';
    }

    isPermissionPending(request: PawnRequestPermission): boolean {
        return this.permissionStatus(request) === 'PENDING';
    }

    canDeletePermission(request: PawnRequestPermission): boolean {
        return !['APPROVED', 'REJECTED'].includes(this.permissionStatus(request));
    }

    approvePermission(request: PawnRequestPermission): void {
        this.updatePermissionStatus(request, 'APPROVED');
    }

    rejectPermission(request: PawnRequestPermission): void {
        this.updatePermissionStatus(request, 'REJECTED');
    }

    private updatePermissionStatus(request: PawnRequestPermission, approvalStatus: 'APPROVED' | 'REJECTED'): void {
        if (!request.id || !this.isPermissionPending(request) || this.permissionActionId) return;
        const action = approvalStatus === 'APPROVED' ? 'approve' : 'reject';
        if (!confirm(`Are you sure you want to ${action} this pawn request?`)) return;

        this.permissionActionId = request.id;
        const input = new CreateOrEditPawnRequestPermissionDto({
            id: request.id,
            ticketNo: request.ticketNo,
            customer: request.customer,
            request: request.request,
            approvalStatus,
            requestedBy: request.requestedBy,
            approvedBy: request.approvedBy,
            newTicketNo: request.newTicketNo,
            reason: request.reason,
        });
        this.permissionService.approveOrRejectRequest(input).pipe(finalize(() => {
            this.permissionActionId = undefined;
            this.cd.detectChanges();
        })).subscribe({
            next: () => {
                this.notify.info(`Pawn request ${approvalStatus.toLowerCase()}d successfully.`);
                this.refreshPawnTicketPage();
            },
            error: (error) => {
                this.notify.error(this.errorMessage(error, `Unable to ${action} pawn request.`));
                this.refreshPawnTicketPage();
            },
        });
    }

    deletePermission(request: PawnRequestPermission): void {
        if (!request.id || !this.canDeletePermission(request) || this.permissionActionId || !confirm('Delete this pawn request?')) return;

        this.permissionActionId = request.id;
        this.permissionService.deletePawnRequestPermission(request.id).pipe(finalize(() => {
            this.permissionActionId = undefined;
            this.cd.detectChanges();
        })).subscribe({
            next: () => {
                this.notify.info('Pawn request deleted.');
                this.refreshPawnTicketPage();
            },
            error: (error) => {
                this.notify.error(this.errorMessage(error, 'Unable to delete pawn request.'));
                this.refreshPawnTicketPage();
            },
        });
    }

    loadCustomers(): void {
        this.lookup.getCustomersForLookup(this.customerFilter).pipe(finalize(() => this.completeInitialLoad())).subscribe((result) => {
            this.customers = result.items || [];
            this.customers.forEach((customer) => this.customerLookup.set(customer.id, customer));
        });
    }

    customerName(customerId: number | undefined): string {
        return customerId ? this.customerLookup.get(customerId)?.fullName || '-' : '-';
    }

    customerNric(customerId: number | undefined): string {
        return customerId ? this.customerLookup.get(customerId)?.nric || '-' : '-';
    }

    ticketStatusClass(status: string | undefined): string {
        switch ((status || '').trim().toUpperCase()) {
            case 'ACTIVE':
            case 'AVAILABLE':
            case 'PAWNED':
                return 'bg-success';
            case 'REDEEMED':
                return 'bg-danger';
            case 'REPAWNED':
                return 'bg-warning text-dark';
            case 'EXPIRED':
                return 'bg-dark';
            case 'PENDING':
                return 'bg-info text-dark';
            default:
                return 'bg-secondary';
        }
    }

    selectCustomer(onAllowed?: () => void): void {
        const customerId = this.ticket.customer;
        this.selectedCustomer = undefined;
        this.customerCDD = new CreateOrEditCustomerCDDDto();
        this.loadingCustomerCDD = false;
        if (!customerId) {
            this.customerRiskRequestId += 1;
            this.checkingCustomerRisk = false;
            this.selectedCustomer = undefined;
            return;
        }

        const requestId = ++this.customerRiskRequestId;
        this.checkingCustomerRisk = true;
        this.ticketService.isHighRiskCustomer(customerId).subscribe({
            next: (isHighRisk) => {
                if (requestId !== this.customerRiskRequestId || this.ticket.customer !== customerId) {
                    return;
                }
                if (isHighRisk) {
                    this.rejectHighRiskCustomer();
                    return;
                }

                this.checkingCustomerRisk = false;
                this.customerService.getViaIdForEdit(customerId).subscribe((result) => {
                    if (requestId !== this.customerRiskRequestId || this.ticket.customer !== customerId) {
                        return;
                    }
                    this.selectedCustomer = result.customer;
                    this.loadCustomerCDD(customerId, onAllowed);
                });
            },
            error: () => {
                if (requestId !== this.customerRiskRequestId) {
                    return;
                }
                this.checkingCustomerRisk = false;
                this.notify.error('Unable to verify the customer risk profile.');
                this.cd.detectChanges();
            },
            complete: () => {
                if (requestId === this.customerRiskRequestId && !this.ticket.customer) {
                    this.checkingCustomerRisk = false;
                }
            },
        });
    }

    private loadCustomerCDD(customerId: number, onLoaded?: () => void): void {
        const requestId = this.customerRiskRequestId;
        this.loadingCustomerCDD = true;
        this.customerCDDService.getViaCustomerId(customerId).subscribe(
            (result) => {
                if (requestId !== this.customerRiskRequestId || this.ticket.customer !== customerId) {
                    return;
                }
                this.customerCDD = result ? new CreateOrEditCustomerCDDDto(result as any) : new CreateOrEditCustomerCDDDto({ customer: customerId } as any);
                if (!this.customerCDD.approvedBy) {
                    this.customerCDD.approvedBy = this.appSession.userId;
                }
                this.loadingCustomerCDD = false;
                this.cd.detectChanges();
                onLoaded?.();
            },
            () => {
                if (requestId !== this.customerRiskRequestId || this.ticket.customer !== customerId) {
                    return;
                }
                this.customerCDD = new CreateOrEditCustomerCDDDto({ customer: customerId, approvedBy: this.appSession.userId } as any);
                this.loadingCustomerCDD = false;
                this.notify.error('Unable to load the customer risk profile.');
                this.cd.detectChanges();
                onLoaded?.();
            }
        );
    }

    private rejectHighRiskCustomer(): void {
        this.checkingCustomerRisk = false;
        Promise.resolve(abp.message.warn(this.highRiskCustomerMessage)).then(() => this.modal.hide());
    }

    private saveTicketAndItems(payload: CreatePawnTicketWithItemsDto): void {
        this.ticketService.createTicketAndPawnItem(payload).pipe(finalize(() => {
            this.saving = false;
            this.cd.detectChanges();
        })).subscribe(
            (result) => {
                if (result !== this.ticketSaveSuccessMessage) {
                    this.notify.error(result || 'Unable to save pawn ticket and items.');
                    return;
                }
                this.notify.info(this.l('SavedSuccessfully'));
                this.modal.hide();
                this.refreshPawnTicketPage();
            },
            (error) => {
                this.notify.error(error?.error?.error?.message || error?.error?.message || error?.message || 'Unable to save pawn ticket and items.');
                this.refreshPawnTicketPage();
            }
        );
    }

    customerIdentity(): string {
        return this.selectedCustomer?.nric || this.selectedCustomer?.passportNo || '';
    }

    countryName(id: number | undefined): string {
        return id ? this.countryNames.get(id) || '' : '';
    }

    updatePledgedDate(value: string): void {
        this.ticket.pledgedDate = value as any;
        const moment = (window as any).moment;
        this.ticket.expiryDate = value && moment ? moment(value).add(6, 'months') : undefined;
    }

    updateItemDescription(item: CreateOrEditPawnItemDto): void {
        const listing = this.itemListings.find((option) => option.id === item.itemListing);
        const status = this.itemStatuses.find((option) => option.id === item.itemStatus);
        item.description = [listing?.description, status?.description].filter(Boolean).join(' ');
        this.cd.detectChanges();
    }

    openCreate(): void {
        if (this.pageLoading || this.ticketsLoading) return;
        this.resetForm();
        this.modal.show(this.editor, { class: 'modal-xl pawn-ticket-modal' });
    }

    openEdit(ticket: PawnTicketDto): void {
        if (this.pageLoading || this.ticketsLoading) return;
        this.resetForm();
        this.ticket.id = ticket.id;
        this.ticketService.getViaIdForEdit(ticket.id).subscribe((result) => {
            this.ticket = result.pawnTicket || this.ticket;
            this.selectCustomer(() => {
                this.pawnItemService.getAllViaPawnTicketId(ticket.id).subscribe((items) => {
                    this.items = (items || []).map((item) => new CreateOrEditPawnItemDto({ ...item, id: undefined }));
                    this.hydrateIncludedItemSelections();
                    if (this.items.length === 0) this.addItem();
                    this.loadDocuments();
                    this.loadPayments();
                    this.modal.show(this.editor, { class: 'modal-xl pawn-ticket-modal' });
                    this.cd.detectChanges();
                });
            });
        });
    }

    requestTicketNumberChange(): void {
        if (!this.ticket.id || this.ticketNumberActionLoading) return;

        const newTicketNumber = window.prompt('Enter the new ticket number:', this.ticket.ticketNo || '')?.trim();
        if (!newTicketNumber || newTicketNumber === this.ticket.ticketNo) return;

        const reason = window.prompt('Please provide the reason for changing the ticket number:')?.trim();
        if (!reason) {
            this.notify.warn('A reason is required for changing the ticket number.');
            return;
        }

        this.ticketNumberActionLoading = true;
        this.ticketService.backdoorEditTicketNumber(newTicketNumber, reason, this.ticket).pipe(finalize(() => {
            this.ticketNumberActionLoading = false;
            this.cd.detectChanges();
        })).subscribe(
            (result) => {
                const message = (result || '').trim();
                if (message === 'Pawn Ticket Number Updated Successfully') {
                    this.ticket.ticketNo = newTicketNumber;
                    this.notify.info(message);
                } else if (message.toLowerCase().startsWith('error:')) {
                    this.notify.error(message);
                } else {
                    this.notify.info(message || 'Unable to change pawn ticket number.');
                }
                this.refreshPawnTicketPage();
            },
            (error) => {
                this.notify.error(this.errorMessage(error, 'Unable to change pawn ticket number.'));
                this.refreshPawnTicketPage();
            }
        );
    }

    deleteTicket(ticket: PawnTicketDto): void {
        if (this.pageLoading || this.ticketsLoading || !ticket.id || !confirm(`Delete pawn ticket ${ticket.ticketNo || ticket.id}?`)) return;

        const reason = window.prompt('Please provide the reason for deleting this pawn ticket:')?.trim();
        if (!reason) {
            this.notify.warn('A reason is required for deleting the pawn ticket.');
            return;
        }

        this.ticketService.delete(ticket.id, reason).subscribe(
            (result) => {
                const message = (result || '').trim();
                if (message === this.ticketDeleteSuccessMessage) {
                    this.notify.info(message);
                } else if (message.toLowerCase().startsWith('error:')) {
                    this.notify.error(message);
                } else {
                    this.notify.info(message || 'Unable to delete pawn ticket.');
                }
                this.refreshPawnTicketPage();
            },
            (error) => {
                this.notify.error(this.errorMessage(error, 'Unable to delete pawn ticket.'));
                this.refreshPawnTicketPage();
            }
        );
    }

    loadDocuments(): void {
        if (!this.ticket.id) {
            this.documents = [];
            return;
        }
        this.documentService.getList(this.ticket.id).subscribe((documents) => {
            this.documents = documents || [];
            this.documents.forEach((document) => this.loadDocumentUrl(document));
            this.cd.detectChanges();
        });
    }

    loadPayments(): void {
        if (!this.ticket.id) {
            this.payments = [];
            return;
        }
        this.paymentService.getByPawnTicketId(this.ticket.id).subscribe((payments) => {
            this.payments = payments || [];
            this.cd.detectChanges();
        });
    }

    paymentTotal(): number {
        return this.payments.reduce((total, payment) => total + (Number(payment.amount) || 0), 0);
    }

    paymentRemaining(): number {
        return Math.max(0, (Number(this.ticket.amount) || 0) - this.paymentTotal());
    }

    addPayment(): void {
        const amount = Number(this.newPaymentAmount) || 0;
        if (!this.ticket.id || amount <= 0) {
            this.notify.warn('Enter a payment amount greater than zero.');
            return;
        }
        if (amount > this.paymentRemaining()) {
            this.notify.error('Payment total cannot exceed the pawn ticket amount.');
            return;
        }
        const payment = new PawnTicketPaymentDto({ id: undefined, pawnTicket: this.ticket.id, amount, paymentMethod: this.newPaymentMethod });
        this.paymentService.create(payment).subscribe(() => {
            this.newPaymentAmount = 0;
            this.newPaymentMethod = undefined;
            this.notify.info('Pawn ticket payment added.');
            this.loadPayments();
        });
    }

    deletePayment(payment: PawnTicketPayment): void {
        if (!payment.id || !confirm('Delete this pawn ticket payment?')) return;
        this.paymentService.delete(payment.id).subscribe(() => {
            this.notify.info('Pawn ticket payment deleted.');
            this.loadPayments();
        });
    }

    paymentMethodName(id: number | undefined): string {
        return this.paymentMethods.find((method) => method.id === id)?.label || '';
    }

    uploadDocument(event: Event): void {
        const file = (event.target as HTMLInputElement).files?.[0];
        if (!file || !this.ticket.id) return;
        this.uploadingDocument = true;
        const fileParameter: FileParameter = { data: file, fileName: file.name };
        this.documentService.upload(this.ticket.id, fileParameter).pipe(finalize(() => (this.uploadingDocument = false))).subscribe(
            () => {
                this.notify.info('Pawn ticket document uploaded.');
                this.loadDocuments();
            },
            () => this.notify.error('Unable to upload pawn ticket document.')
        );
        (event.target as HTMLInputElement).value = '';
    }

    deleteDocument(document: PawnTicketDocument): void {
        if (!document.id || !confirm(`Delete ${document.originalFileName}?`)) return;
        this.documentService.delete(document.id).subscribe(() => {
            this.revokeDocumentUrl(document);
            this.notify.info('Pawn ticket document deleted.');
            this.loadDocuments();
        });
    }

    isImage(document: PawnTicketDocument): boolean {
        return !!document.contentType?.startsWith('image/');
    }

    private loadDocumentUrl(document: PawnTicketDocument): void {
        if (!document.id || this.documentUrls.has(document.id)) return;
        this.documentService.download(document.id).subscribe((response) => {
            this.documentUrls.set(document.id, URL.createObjectURL(response.data));
            this.cd.detectChanges();
        });
    }

    private revokeDocumentUrl(document: PawnTicketDocument): void {
        if (!document.id) return;
        const url = this.documentUrls.get(document.id);
        if (url) URL.revokeObjectURL(url);
        this.documentUrls.delete(document.id);
    }

    selectTicket(): void {
        const selected = this.ticketOptions.find((ticket) => ticket.id === this.selectedTicketId);
        if (selected) {
            this.ticketService.getViaIdForEdit(selected.id).subscribe((result) => {
                this.ticket = result.pawnTicket || this.ticket;
                this.selectCustomer();
                this.pawnItemService.getAllViaPawnTicketId(selected.id).subscribe((items) => {
                    this.items = (items || []).map((item) => new CreateOrEditPawnItemDto({ ...item, id: undefined }));
                    this.hydrateIncludedItemSelections();
                    this.items.forEach((item) => this.updateItemDescription(item));
                    if (this.items.length === 0) this.addItem();
                });
            });
        } else {
            this.ticket.id = 0;
            this.ticket.ticketNo = undefined;
        }
    }

    addItem(): void {
        const item = new CreateOrEditPawnItemDto();
        item.quantity = 1;
        item.weight = 0;
        item.length = 0;
        item.includedItemWeight = 0;
        item.includedItemValue = 0;
        this.items.push(item);
        this.includedItemSelections.push([]);
    }

    removeItem(index: number): void {
        this.items.splice(index, 1);
        this.includedItemSelections.splice(index, 1);
        this.calculate();
    }

    updateIncludedItems(item: CreateOrEditPawnItemDto, index: number): void {
        item.includedItem = (this.includedItemSelections[index] || []).join(',');
    }

    private hydrateIncludedItemSelections(): void {
        this.includedItemSelections = this.items.map((item) =>
            (item.includedItem || '')
                .split(',')
                .map((value) => Number(value.trim()))
                .filter((value) => Number.isInteger(value) && value > 0)
        );
    }

    private serializeIncludedItemSelections(): void {
        this.items.forEach((item, index) => this.updateIncludedItems(item, index));
    }

    calculate(force = false): void {
        const changed = this.items.some((item) => item.weight > 0 && item.goldType);
        if ((!changed && !force) || this.calculating) return;
        this.calculating = true;
        const payload = new CreatePawnTicketWithItemsDto({ ticket: this.ticket, items: this.items });
        this.ticketService.dynamicCalculate(payload).pipe(finalize(() => (this.calculating = false))).subscribe((result) => {
            this.ticket = result;
            this.cd.detectChanges();
        });
    }

    save(): void {
        if (!this.ticket.customer) {
            this.notify.warn('Please select a customer.');
            return;
        }
        if (!this.ticket.generalSetup) {
            this.notify.warn('Please select an outlet.');
            return;
        }
        if (!this.ticket.pledgedDate) {
            this.notify.warn('Please select a pledged date.');
            return;
        }
        if (this.ticket.amount === undefined || this.ticket.amount === null || this.ticket.amount < 0) {
            this.notify.warn('Please enter an amount of zero or greater.');
            return;
        }
        if (this.items.length === 0) {
            this.notify.warn('Please add at least one pawn item.');
            return;
        }
        if (this.checkingCustomerRisk) {
            return;
        }
        if (this.loadingCustomerCDD) {
            return;
        }
        if (!this.ticket.customer) {
            return;
        }
        this.saving = true;
        this.serializeIncludedItemSelections();
        this.items.forEach((item) => (item.pawnTicket = this.ticket.id || undefined));
        const payload = new CreatePawnTicketWithItemsDto({ ticket: this.ticket, items: this.items });
        this.customerCDD.customer = this.ticket.customer;
        this.customerCDDService.createOrEdit(this.customerCDD).subscribe(
            () => this.saveTicketAndItems(payload),
            () => {
                this.saving = false;
                this.notify.error('Unable to save customer risk profile.');
                this.cd.detectChanges();
            }
        );
    }

    resetForm(): void {
        this.ticket = new CreateOrEditPawnTicketDto();
        this.ticket.weight = 0;
        this.ticket.value = 0;
        this.ticket.amount = 0;
        this.ticket.monthlyCustody = 0;
        this.ticket.serviceCharge = 0;
        this.ticket.pledgedDate = (window as any).moment();
        this.ticket.expiryDate = (window as any).moment(this.ticket.pledgedDate).add(6, 'months');
        this.items = [];
        this.includedItemSelections = [];
        this.payments = [];
        this.newPaymentAmount = 0;
        this.newPaymentMethod = undefined;
        this.selectedTicketId = undefined;
        this.selectedCustomer = undefined;
        this.customerCDD = new CreateOrEditCustomerCDDDto();
        this.loadingCustomerCDD = false;
        this.checkingCustomerRisk = false;
        this.customerRiskRequestId += 1;
        this.addItem();
    }
}
