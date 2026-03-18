import { MessageToExtension } from '../shared/types';

interface VsCodeApi {
  postMessage(message: MessageToExtension): void;
  getState(): any;
  setState(state: any): void;
}

declare function acquireVsCodeApi(): VsCodeApi;

export const vscode = acquireVsCodeApi();
