import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CreateResearchTaskRequest,
  ResearchTask,
  UpdateResearchTaskRequest,
} from './research-task.models';

@Injectable({ providedIn: 'root' })
export class ResearchTasksService {
  private readonly http = inject(HttpClient);

  /** The current user's tasks, newest first. */
  getAll(): Observable<ResearchTask[]> {
    return this.http.get<ResearchTask[]>('/api/tasks');
  }

  getById(id: string): Observable<ResearchTask> {
    return this.http.get<ResearchTask>(`/api/tasks/${id}`);
  }

  create(request: CreateResearchTaskRequest): Observable<ResearchTask> {
    return this.http.post<ResearchTask>('/api/tasks', request);
  }

  update(id: string, request: UpdateResearchTaskRequest): Observable<ResearchTask> {
    return this.http.put<ResearchTask>(`/api/tasks/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/tasks/${id}`);
  }
}
