import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SharedModule } from '@shared/shared.module';
import { RepawnRecordsRoutingModule } from './repawn-records-routing.module';
import { RepawnRecordsComponent } from './repawn-records.component';

@NgModule({
    imports: [CommonModule, FormsModule, SharedModule, RepawnRecordsRoutingModule, RepawnRecordsComponent],
})
export class RepawnRecordsModule {}
