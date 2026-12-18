const { contextBridge, ipcRenderer } = require('electron');
contextBridge.exposeInMainWorld('petAPI', {
  screenInfo: () => ipcRenderer.invoke('screen-info'),
  moveWindow: (x, y) => ipcRenderer.send('move-window', x, y),
  setClickThrough: (on) => ipcRenderer.send('click-through', on),
  cursor: () => ipcRenderer.invoke('cursor'),
  quit: () => ipcRenderer.send('quit'),
});
