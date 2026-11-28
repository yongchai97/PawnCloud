import { Inject, Injectable, Optional } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { API_BASE_URL } from './service-proxies';

export interface RepawnRecordPayment {
    id?: number;
    repawnRecord?: number;
    amount: number;
    paymentMethod?: number;
}

@Injectable({ providedIn: 'root' })
export class RepawnRecordPaymentService {
    constructor(private http: HttpClient, @Optional() @Inject(API_BASE_URL) private baseUrl?: string) {}

    getByRepawnRecordId(repawnRecordId: number): Observable<RepawnRecordPayment[]> {
        return this.http
            .get<any>(`${this.baseUrl ?? ''}/api/services/app/RepawnRecord/GetRepawnRecordPayments`, {
                params: { repawnRecordId: repawnRecordId.toString() },
            })
            .pipe(map((response) => response?.result || response || []));
    }
}