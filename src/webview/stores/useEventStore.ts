import { create } from 'zustand';
import { DemEvent, Connection, QueryResult } from '../../shared/types';

interface EventStoreState {
  events: DemEvent[];
  connections: Connection[];
  selectedEventId: string | null;
  queryResult: QueryResult | null;
  isExecuting: boolean;
  error: string | null;

  setEvents: (events: DemEvent[]) => void;
  setConnections: (connections: Connection[]) => void;
  selectEvent: (id: string | null) => void;
  setQueryResult: (result: QueryResult | null) => void;
  setIsExecuting: (executing: boolean) => void;
  setError: (error: string | null) => void;

  getSelectedEvent: () => DemEvent | undefined;
}

export const useEventStore = create<EventStoreState>((set, get) => ({
  events: [],
  connections: [],
  selectedEventId: null,
  queryResult: null,
  isExecuting: false,
  error: null,

  setEvents: (events) => set({ events }),
  setConnections: (connections) => set({ connections }),
  selectEvent: (id) => set({ selectedEventId: id }),
  setQueryResult: (result) => set({ queryResult: result, isExecuting: false }),
  setIsExecuting: (executing) => set({ isExecuting: executing, error: null }),
  setError: (error) => set({ error }),

  getSelectedEvent: () => {
    const { events, selectedEventId } = get();
    return events.find((e) => e.id === selectedEventId);
  },
}));
