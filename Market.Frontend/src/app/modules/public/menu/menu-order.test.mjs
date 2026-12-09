import assert from 'node:assert/strict';
import { test } from 'node:test';
import { orderMenu } from './menu-order.ts';

test('sorts known coffees first and places an unlisted coffee last', () => {
  const categoryId = 1;
  const menu = {
    categories: [{ id: categoryId, name: 'Kafa' }],
    products: ['Americano', 'Cappuccino', 'Espresso'].map((name, index) => ({
      id: index + 1,
      name,
      description: null,
      price: 3,
      categoryId,
      imageUrl: null,
    })),
  };

  const result = orderMenu(menu);

  assert.deepEqual(
    result.products.map((product) => product.name),
    ['Espresso', 'Cappuccino', 'Americano'],
  );
});

test('sorts categories and groups products in the same order', () => {
  const menu = {
    categories: [
      { id: 2, name: 'Topli napici' },
      { id: 1, name: 'Kafa' },
    ],
    products: [
      { id: 1, name: 'Čaj', categoryId: 2 },
      { id: 2, name: 'Cappuccino', categoryId: 1 },
      { id: 3, name: 'Espresso', categoryId: 1 },
    ].map((product) => ({
      ...product,
      description: null,
      price: 3,
      imageUrl: null,
    })),
  };

  const result = orderMenu(menu);

  assert.deepEqual(result.categories.map((category) => category.name), [
    'Kafa',
    'Topli napici',
  ]);
  assert.deepEqual(result.products.map((product) => product.name), [
    'Espresso',
    'Cappuccino',
    'Čaj',
  ]);
});
