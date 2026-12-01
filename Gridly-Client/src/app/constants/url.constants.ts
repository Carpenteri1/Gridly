export const urlConstants = {
  icon: { search: '/api/icon/search' },
  rowColumn: { get: '/api/row/get', batchSave: '/api/row/batchSave' },
  version: { get: '/api/version/get' },
  widget: { get: '/api/widget/get' },
  weather: { get: '/api/weather/get', getStoredWeatherData: '/api/weather/getstoredweatherdata',getVisualCrossingData: '/api/weather/getvisualcrossingdata', save: '/api/weather/save' },
  providerKey: { getLocalStatus: '/api/keyProvider/local/status', getRemoteStatus: '/api/keyProvider/remote/status', save: '/api/keyProvider/save' },
  header: { githubReleaseUrl: 'https://github.com/Carpenteri1/Gridly/releases/tag/' },
} as const;
