import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, EMPTY, forkJoin } from 'rxjs';
import { catchError, finalize, tap } from 'rxjs/operators';
import { toSignal } from '@angular/core/rxjs-interop';
import { TopTrainingViewModel, TopUserViewModel } from '../../core/models/leaderboard.models';
import { api } from '../../core/api';

@Injectable({ providedIn: 'root' })
export class LeaderboardService {
  private readonly http = inject(HttpClient);

  private readonly _topTrainings$ = new BehaviorSubject<TopTrainingViewModel[]>([]);
  private readonly _topUsers$ = new BehaviorSubject<TopUserViewModel[]>([]);
  private readonly _loading$ = new BehaviorSubject<boolean>(false);

  readonly topTrainings$ = this._topTrainings$.asObservable();
  readonly topUsers$ = this._topUsers$.asObservable();
  readonly loading$ = this._loading$.asObservable();

  readonly topTrainings = toSignal(this._topTrainings$, { initialValue: [] });
  readonly topUsers = toSignal(this._topUsers$, { initialValue: [] });
  readonly loading = toSignal(this._loading$, { initialValue: false });

  loadLeaderboard(): void {
    this._loading$.next(true);
    forkJoin({
      trainings: this.http.get<TopTrainingViewModel[]>(api('/api/leaderboard/top-trainings')),
      users: this.http.get<TopUserViewModel[]>(api('/api/leaderboard/top-users'))
    }).pipe(
      tap(({ trainings, users }) => {
        this._topTrainings$.next(trainings);
        this._topUsers$.next(users);
      }),
      catchError(() => EMPTY),
      finalize(() => this._loading$.next(false))
    ).subscribe();
  }
}
