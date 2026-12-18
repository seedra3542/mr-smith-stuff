const { app, BrowserWindow, Tray, Menu, ipcMain, screen, nativeImage } = require('electron');
const path = require('path');

const W = 260, H = 260;
let win, tray;

function createWindow() {
  const wa = screen.getPrimaryDisplay().workArea;
  win = new BrowserWindow({
    width: W, height: H, x: wa.x + 200, y: wa.y + wa.height - H,
    transparent: true, frameless: true, frame: false, hasShadow: false,
    resizable: false, skipTaskbar: true, alwaysOnTop: true, focusable: true,
    webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true },
  });
  win.setAlwaysOnTop(true, 'screen-saver');
  win.setVisibleOnAllWorkspaces(true, { visibleOnFullScreen: true });
  win.setIgnoreMouseEvents(true, { forward: true });
  win.loadFile('index.html');
}

app.whenReady().then(() => {
  createWindow();
  const icon = nativeImage.createFromDataURL(
    'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAGElEQVR4nGNgGAWjYBSMglEwCkbBKBgFABAAAAH+3qKkAAAAAElFTkSuQmCC');
  tray = new Tray(icon);
  tray.setToolTip('Mr Smith');
  tray.setContextMenu(Menu.buildFromTemplate([
    { label: 'Show Mr Smith', click: () => win.show() },
    { label: 'Quit', click: () => app.quit() },
  ]));
});

ipcMain.handle('screen-info', () => {
  const d = screen.getPrimaryDisplay();
  return { workArea: d.workArea, size: [W, H] };
});
ipcMain.on('move-window', (_e, x, y) => win && win.setPosition(Math.round(x), Math.round(y)));
ipcMain.on('click-through', (_e, on) => win && win.setIgnoreMouseEvents(on, { forward: true }));
ipcMain.handle('cursor', () => screen.getCursorScreenPoint());
ipcMain.on('quit', () => app.quit());
app.on('window-all-closed', () => app.quit());
