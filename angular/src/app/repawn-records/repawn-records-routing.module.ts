import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { RepawnRecordsComponent } from './repawn-records.component';

@NgModule({
    imports: [RouterModule.forChild([{ path: '', component: RepawnRecordsComponent }])],
    exports: [RouterModule],
})
export class RepawnRecordsRoutingModule {}
