import React, { useEffect, useState } from 'react';
import { useEventStore } from '../stores/useEventStore';
import { vscode } from '../vscode';

export const QueryEditor: React.FC = () => {
  const { events, selectedEventId } = useEventStore();
  const selectedEvent = events.find((e) => e.id === selectedEventId);

  const [name, setName] = useState('');
  const [query, setQuery] = useState('');
  const [dirty, setDirty] = useState(false);

  useEffect(() => {
    if (selectedEvent) {
      setName(selectedEvent.name);
      setQuery(selectedEvent.query);
      setDirty(false);
    }
  }, [selectedEventId]);

  const handleSave = () => {
    if (selectedEvent) {
      vscode.postMessage({
        type: 'updateEvent',
        data: { ...selectedEvent, name, query },
      });
      setDirty(false);
    }
  };

  const handleExecute = () => {
    if (query.trim()) {
      vscode.postMessage({
        type: 'executeQuery',
        query,
        connectionId: selectedEvent?.connectionId,
      });
    }
  };

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.ctrlKey && e.key === 'Enter') {
      e.preventDefault();
      handleExecute();
    }
    if (e.ctrlKey && e.key === 's') {
      e.preventDefault();
      handleSave();
    }
  };

  if (!selectedEvent) {
    return (
      <div className="query-editor empty">
        <p>Select an event or create a new one</p>
      </div>
    );
  }

  return (
    <div className="query-editor" onKeyDown={handleKeyDown}>
      <div className="query-editor-header">
        <input
          className="event-name-input"
          value={name}
          onChange={(e) => { setName(e.target.value); setDirty(true); }}
          placeholder="Event name"
        />
        <div className="query-editor-actions">
          <button onClick={handleSave} disabled={!dirty} title="Save (Ctrl+S)">
            Save
          </button>
          <button onClick={handleExecute} disabled={!query.trim()} title="Execute (Ctrl+Enter)">
            Execute
          </button>
        </div>
      </div>
      <textarea
        className="query-textarea"
        value={query}
        onChange={(e) => { setQuery(e.target.value); setDirty(true); }}
        placeholder="Enter SQL query..."
        spellCheck={false}
      />
    </div>
  );
};
