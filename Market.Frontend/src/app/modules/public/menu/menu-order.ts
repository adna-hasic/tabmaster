import type { GetMenuQueryDto } from '../../../api-services/catalog/catalog-api.model';

const menuOrder = [
  {
    category: 'Kafa',
    products: [
      'Espresso',
      'Produžena kafa',
      'Cappuccino',
      'Flat white',
      'Caffè latte',
    ],
  },
  {
    category: 'Topli napici',
    products: [
      'Čaj',
      'Kakao',
      'Topla čokolada',
      'Bijela topla čokolada',
      'Matcha latte',
    ],
  },
  {
    category: 'Hladni napici',
    products: [
      'Ledena kafa',
      'Iced latte',
      'Frappe',
      'Ledeni čaj',
      'Milkshake od jagode',
      'Milkshake od čokolade',
    ],
  },
  {
    category: 'Prirodni sokovi',
    products: [
      'Limunada',
      'Cijeđena narandža',
      'Sok od jabuke',
      'Cijeđeni mix',
    ],
  },
  {
    category: 'Bezalkoholna pića',
    products: [
      'Negazirana voda',
      'Mineralna voda',
      'Coca-Cola',
      'Coca-Cola Zero',
      'Fanta',
      'Sprite',
      'Schweppes Bitter Lemon',
      'Red Bull',
    ],
  },
  {
    category: 'Slatki zalogaji',
    products: [
      'Croissant',
      'Cookie',
      'Muffin',
      'Donut',
      'Brownie',
      'Tiramisu',
      'Lotus cup',
      'Pistacija cup',
    ],
  },
];

function normalizeName(name: string): string {
  return name.trim().normalize('NFC').toLocaleLowerCase('bs-BA');
}

const categoryOrder = new Map(menuOrder.map(({ category, products }, index) => [
  normalizeName(category),
  {
    index,
    products: new Map(products.map((name, position) => [normalizeName(name), position])),
  },
]));

export function orderMenu(menu: GetMenuQueryDto): GetMenuQueryDto {
  const categories = [...menu.categories].sort((first, second) =>
    (categoryOrder.get(normalizeName(first.name))?.index ?? menuOrder.length) -
    (categoryOrder.get(normalizeName(second.name))?.index ?? menuOrder.length)
  );

  const categoriesById = new Map(categories.map((category, index) => [
    category.id,
    { index, order: categoryOrder.get(normalizeName(category.name)) },
  ]));

  const products = [...menu.products].sort((first, second) => {
    const firstCategory = categoriesById.get(first.categoryId);
    const secondCategory = categoriesById.get(second.categoryId);
    const byCategory =
      (firstCategory?.index ?? categories.length) - (secondCategory?.index ?? categories.length);

    if (byCategory !== 0 || first.categoryId !== second.categoryId) {
      return byCategory;
    }

    const productOrder = firstCategory?.order?.products;
    const fallback = productOrder?.size ?? 0;
    return (productOrder?.get(normalizeName(first.name)) ?? fallback) -
      (productOrder?.get(normalizeName(second.name)) ?? fallback);
  });

  return { categories, products };
}
