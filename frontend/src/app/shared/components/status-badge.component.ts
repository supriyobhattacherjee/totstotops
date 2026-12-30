import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { EntityStatus } from '../../core/models/application-dtos';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-status-badge',
  template: `
    <span class="status" [class.published]="status() === EntityStatus.Published" [class.archived]="status() === EntityStatus.Archived">
      {{ label() }}
    </span>
  `,
  styles: `
    .status { display:inline-block; padding:5px 8px; border-radius:12px; background:#fff5e6; color:#a57527; font-size:8px; font-weight:750; }
    .status.published { background:#eaf7f0; color:#418466; }
    .status.archived { background:#f2f2f4; color:#818792; }
  `,
})
export class StatusBadgeComponent {
  readonly EntityStatus = EntityStatus;
  readonly status = input.required<EntityStatus>();
  readonly label = computed(() => EntityStatus[this.status()]);
}
