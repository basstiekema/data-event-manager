import * as vscode from 'vscode';
import { EventStore } from './eventStore';
import { ConnectionManager } from './connectionManager';
import { SqlExecutor } from './sqlExecutor';
import { MessageToExtension } from '../shared/types';

export class DataEventManagerProvider implements vscode.WebviewViewProvider {
  public static readonly viewType = 'dataEventManager.mainView';

  private view?: vscode.WebviewView;
  private eventStore: EventStore;
  private connectionManager: ConnectionManager;
  private sqlExecutor: SqlExecutor;

  constructor(private readonly context: vscode.ExtensionContext) {
    this.eventStore = new EventStore(context);
    this.connectionManager = new ConnectionManager(context);
    this.sqlExecutor = new SqlExecutor();
  }

  resolveWebviewView(webviewView: vscode.WebviewView): void {
    this.view = webviewView;

    webviewView.webview.options = {
      enableScripts: true,
      localResourceRoots: [
        vscode.Uri.joinPath(this.context.extensionUri, 'dist', 'webview'),
      ],
    };

    webviewView.webview.html = this.getHtml(webviewView.webview);

    webviewView.webview.onDidReceiveMessage(
      (message: MessageToExtension) => this.handleMessage(message),
      undefined,
      this.context.subscriptions,
    );
  }

  private async handleMessage(message: MessageToExtension): Promise<void> {
    try {
      switch (message.type) {
        case 'getEvents':
          this.postMessage({ type: 'events', data: this.eventStore.getAll() });
          break;

        case 'getConnections':
          this.postMessage({
            type: 'connections',
            data: this.connectionManager.getAll(),
          });
          break;

        case 'createEvent': {
          await this.eventStore.create(message.data);
          this.postMessage({ type: 'events', data: this.eventStore.getAll() });
          break;
        }

        case 'updateEvent': {
          await this.eventStore.update(message.data);
          this.postMessage({ type: 'events', data: this.eventStore.getAll() });
          break;
        }

        case 'deleteEvent': {
          await this.eventStore.delete(message.id);
          this.postMessage({ type: 'events', data: this.eventStore.getAll() });
          break;
        }

        case 'cloneEvent': {
          await this.eventStore.clone(message.id);
          this.postMessage({ type: 'events', data: this.eventStore.getAll() });
          break;
        }

        case 'executeQuery': {
          const conn = message.connectionId
            ? this.connectionManager.getById(message.connectionId)
            : this.connectionManager.getDefault();

          if (!conn) {
            this.postMessage({
              type: 'error',
              message: 'No database connection configured',
            });
            return;
          }

          this.postMessage({ type: 'queryStart' });
          await this.sqlExecutor.connect(conn);
          const result = await this.sqlExecutor.execute(message.query);
          this.postMessage({ type: 'queryResult', data: result });
          break;
        }

        case 'saveConnection': {
          await this.connectionManager.save(message.data);
          this.postMessage({
            type: 'connections',
            data: this.connectionManager.getAll(),
          });
          break;
        }

        case 'deleteConnection': {
          await this.connectionManager.delete(message.id);
          this.postMessage({
            type: 'connections',
            data: this.connectionManager.getAll(),
          });
          break;
        }

        case 'testConnection': {
          const testConn = message.data as any;
          const error = await this.sqlExecutor.testConnection({
            id: 'test',
            name: 'test',
            isDefault: false,
            ...testConn,
          });
          if (error) {
            this.postMessage({ type: 'error', message: `Connection failed: ${error}` });
          } else {
            this.postMessage({ type: 'error', message: 'Connection successful!' });
          }
          break;
        }
      }
    } catch (err) {
      this.postMessage({
        type: 'error',
        message: err instanceof Error ? err.message : String(err),
      });
    }
  }

  private postMessage(message: any): void {
    this.view?.webview.postMessage(message);
  }

  private getHtml(webview: vscode.Webview): string {
    const scriptUri = webview.asWebviewUri(
      vscode.Uri.joinPath(this.context.extensionUri, 'dist', 'webview', 'index.js'),
    );
    const styleUri = webview.asWebviewUri(
      vscode.Uri.joinPath(this.context.extensionUri, 'dist', 'webview', 'index.css'),
    );
    const nonce = getNonce();

    return `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src ${webview.cspSource} 'unsafe-inline'; script-src 'nonce-${nonce}';">
  <link href="${styleUri}" rel="stylesheet">
  <title>DataEventManager</title>
</head>
<body>
  <div id="root"></div>
  <script nonce="${nonce}" src="${scriptUri}"></script>
</body>
</html>`;
  }
}

function getNonce(): string {
  let text = '';
  const possible = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789';
  for (let i = 0; i < 32; i++) {
    text += possible.charAt(Math.floor(Math.random() * possible.length));
  }
  return text;
}
