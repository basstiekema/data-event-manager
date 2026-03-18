export interface DemEvent {
  id: string;
  name: string;
  query: string;
  connectionId?: string;
  sortOrder: number;
  category?: string;
  description?: string;
  createdAt: string;
  updatedAt: string;
}

export interface Connection {
  id: string;
  name: string;
  server: string;
  database: string;
  authType: 'windows' | 'sql';
  username?: string;
  isDefault: boolean;
}

export interface QueryResult {
  columns: string[];
  rows: Record<string, unknown>[];
  rowCount: number;
  duration: number;
  error?: string;
}

export type MessageToWebview =
  | { type: 'events'; data: DemEvent[] }
  | { type: 'connections'; data: Connection[] }
  | { type: 'queryResult'; data: QueryResult }
  | { type: 'queryStart' }
  | { type: 'error'; message: string };

export type MessageToExtension =
  | { type: 'getEvents' }
  | { type: 'getConnections' }
  | { type: 'createEvent'; data: Partial<DemEvent> }
  | { type: 'updateEvent'; data: DemEvent }
  | { type: 'deleteEvent'; id: string }
  | { type: 'cloneEvent'; id: string }
  | { type: 'executeQuery'; query: string; connectionId?: string }
  | { type: 'saveConnection'; data: Partial<Connection> }
  | { type: 'deleteConnection'; id: string }
  | { type: 'testConnection'; data: Partial<Connection> };
