import * as vscode from 'vscode';
import { DataEventManagerProvider } from './webviewProvider';

export function activate(context: vscode.ExtensionContext): void {
  const provider = new DataEventManagerProvider(context);

  context.subscriptions.push(
    vscode.window.registerWebviewViewProvider(
      DataEventManagerProvider.viewType,
      provider,
    ),
  );

  context.subscriptions.push(
    vscode.commands.registerCommand('dataEventManager.openPanel', () => {
      vscode.commands.executeCommand('dataEventManager.mainView.focus');
    }),
  );
}

export function deactivate(): void {}
