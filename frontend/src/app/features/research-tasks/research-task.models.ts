// The Tasks API's contracts (backend: Labnote.Tasks.Application/Features/ResearchTasks/Dtos and
// Labnote.Tasks.Domain/Enums). Enums travel as their names.

export const RESEARCH_TASK_STATUSES = ['Pending', 'InProgress', 'Completed'] as const;
export type ResearchTaskStatus = (typeof RESEARCH_TASK_STATUSES)[number];

export const RESEARCH_TASK_CATEGORIES = [
  'LiteratureReview',
  'DataCollection',
  'Experiment',
  'Analysis',
  'Documentation',
  'Other',
] as const;
export type ResearchTaskCategory = (typeof RESEARCH_TASK_CATEGORIES)[number];

export interface ResearchTask {
  id: string;
  title: string;
  description: string | null;
  status: ResearchTaskStatus;
  category: ResearchTaskCategory;
  /** A calendar date, `YYYY-MM-DD`. */
  dueDate: string | null;
  /** ISO 8601 instant. */
  createdAt: string;
  /** ISO 8601 instant, or null for a task that has never been changed. */
  updatedAt: string | null;
}

/** New tasks always start as Pending, so there is no status to send. */
export interface CreateResearchTaskRequest {
  title: string;
  description: string | null;
  category: ResearchTaskCategory;
  dueDate: string | null;
}

export interface UpdateResearchTaskRequest {
  title: string;
  description: string | null;
  status: ResearchTaskStatus;
  category: ResearchTaskCategory;
  dueDate: string | null;
}

/** An update together with the task it is for. */
export interface ResearchTaskUpdate {
  id: string;
  request: UpdateResearchTaskRequest;
}

/** A task dropped on another status. */
export interface ResearchTaskMove {
  task: ResearchTask;
  status: ResearchTaskStatus;
}

export const RESEARCH_TASK_STATUS_LABELS: Record<ResearchTaskStatus, string> = {
  Pending: 'Pending',
  InProgress: 'In progress',
  Completed: 'Completed',
};

export const RESEARCH_TASK_CATEGORY_LABELS: Record<ResearchTaskCategory, string> = {
  LiteratureReview: 'Literature review',
  DataCollection: 'Data collection',
  Experiment: 'Experiment',
  Analysis: 'Analysis',
  Documentation: 'Documentation',
  Other: 'Other',
};
