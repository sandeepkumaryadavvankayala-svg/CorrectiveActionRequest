import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthSession } from '../../core/auth/auth.models';
import { getApiErrorMessage } from '../../core/auth/api-error';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-dashboard-page',
  imports: [DatePipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardPage implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly user = this.auth.user;
  readonly sessions = signal<AuthSession[]>([]);
  readonly isLoading = signal(true);
  readonly isLoggingOut = signal(false);
  readonly errorMessage = signal('');

  ngOnInit(): void {
    this.loadSessions();
  }

  loadSessions(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.auth
      .getSessions()
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (sessions) => this.sessions.set(sessions),
        error: (error: unknown) => this.errorMessage.set(getApiErrorMessage(error)),
      });
  }

  logout(): void {
    if (this.isLoggingOut()) {
      return;
    }

    this.isLoggingOut.set(true);
    this.auth
      .logout()
      .pipe(finalize(() => this.isLoggingOut.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl('/login'),
        error: () =>
          void this.router.navigateByUrl('/login', {
            state: {
              notice:
                'You are signed out on this device, but the API could not revoke the server session. It will expire automatically.',
            },
          }),
      });
  }
}
