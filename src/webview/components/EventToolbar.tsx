import React from 'react';
import { useEventStore } from '../stores/useEventStore';
import { vscode } from '../vscode';

export const EventToolbar: React.FC = () => {
  const { selectedEventId } = useEventStore();

  const handleNew = () => {
    vscode.postMessage({ type: 'createEvent', data: { name: 'New Event', query: '' } });
  };

  const handleClone = () => {
    if (selectedEventId) {
      vscode.postMessage({ type: 'cloneEvent', id: selectedEventId });
    }
  };

  const handleDelete = () => {
    if (selectedEventId) {
      vscode.postMessage({ type: 'deleteEvent', id: selectedEventId });
    }
  };

  return (
    <div className="event-toolbar">
      <button onClick={handleNew} title="New Event">+</button>
      <button onClick={handleClone} disabled={!selectedEventId} title="Clone Event">Clone</button>
      <button onClick={handleDelete} disabled={!selectedEventId} title="Delete Event">Del</button>
    </div>
  );
};
