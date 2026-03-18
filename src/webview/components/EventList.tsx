import React from 'react';
import { useEventStore } from '../stores/useEventStore';
import { vscode } from '../vscode';

export const EventList: React.FC = () => {
  const { events, selectedEventId, selectEvent } = useEventStore();

  const handleClick = (id: string) => {
    selectEvent(id);
  };

  const handleDoubleClick = (id: string) => {
    const event = events.find((e) => e.id === id);
    if (event) {
      vscode.postMessage({ type: 'executeQuery', query: event.query, connectionId: event.connectionId });
    }
  };

  return (
    <div className="event-list">
      <div className="event-list-header">Events</div>
      <div className="event-list-items">
        {events.length === 0 && (
          <div className="event-list-empty">No events yet. Click + to create one.</div>
        )}
        {events.map((event) => (
          <div
            key={event.id}
            className={`event-item ${event.id === selectedEventId ? 'selected' : ''}`}
            onClick={() => handleClick(event.id)}
            onDoubleClick={() => handleDoubleClick(event.id)}
            title={event.description || `Double-click to execute`}
          >
            {event.name}
          </div>
        ))}
      </div>
    </div>
  );
};
