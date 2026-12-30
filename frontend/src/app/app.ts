import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ApiErrorService } from './core/services/api-error.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet],
  selector: 'app-root',
  styles: [`
    .global-error { position:fixed; z-index:100; top:12px; left:50%; transform:translateX(-50%); width:min(680px,calc(100% - 24px)); display:flex; justify-content:space-between; gap:15px; padding:12px 15px; border:1px solid #f1c8c4; border-radius:9px; background:#fff4f2; box-shadow:0 6px 24px #44221b20; color:#8e352d; font-size:11px; }
    .global-error strong { margin-right:5px; }.global-error button { border:0; background:transparent; color:inherit; font-size:17px; line-height:1; }
  `],
  templateUrl: './app.html',
})
export class App {
  readonly errors = inject(ApiErrorService);
}
