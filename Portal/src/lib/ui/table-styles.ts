export const TABLE_MIN_WIDTH = 860;

export const TABLE_CONTAINER_SX = {
  maxHeight: '70vh',
};

export function tableSx(minWidth: number = TABLE_MIN_WIDTH) {
  return {
    minWidth,
    '& .MuiTableCell-root': {
      px: 1.25,
      py: 0.75,
    },
  };
}

export const TABLE_SX = tableSx();
