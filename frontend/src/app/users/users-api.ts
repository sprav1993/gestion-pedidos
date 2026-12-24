import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { NewUser, User } from './user';

@Injectable({ providedIn: 'root' })
export class UsersApi {
  private readonly http = inject(HttpClient);

  create(user: NewUser): Observable<User> {
    return this.http.post<User>('/api/users', user);
  }

  changePassword(userId: number, password: string): Observable<void> {
    return this.http.put<void>(`/api/users/${userId}/password`, { password });
  }
}
