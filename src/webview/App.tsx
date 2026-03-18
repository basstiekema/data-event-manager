import React, { useEffect } from 'react';
import { EventList } from './components/EventList';
import { EventToolbar } from './components/EventToolbar';
import { QueryEditor } from './components/QueryEditor';
import { ResultsPanel } from './components/ResultsPanel';
import { ConnectionPicker } from './components/ConnectionPicker';
import { useEventStore } from './stores/useEventStore';
import { vscode } from './vscode';
import { MessageToWebview } from '../shared/types';
import './styles.css';

export const App: React.FC = () => {
  const { setEvents, setConnections, setQueryResult, setIsExecuting, setError } =
    useEventStore();

  useEffect(() => {
    const handleMessage = (event: MessageEvent<MessageToWebview>) => {
      const message = event.data;
      switch (message.type) {
        case 'events':
          setEvents(message.data);
          break;
        case 'connections':
          setConnections(message.data);
          break;
        case 'queryResult':
          setQueryResult(message.data);
          break;
        case 'queryStart':
          setIsExecuting(true);
          break;
        case 'error':
          setError(message.message);
          break;
      }
    };

    window.addEventListener('message', handleMessage);

    vscode.postMessage({ type: 'getEvents' });
    vscode.postMessage({ type: 'getConnections' });

    return () => window.removeEventListener('message', handleMessage);
  }, []);

  return (
    <div className="app">
      <div className="app-header">
        <ConnectionPicker />
      </div>
      <div className="app-body">
        <div className="app-sidebar">
          <EventList />
          <EventToolbar />
        </div>
        <div className="app-main">
          <QueryEditor />
          <ResultsPanel />
        </div>
      </div>
    </div>
  );
};
