using Elastic.Clients.Elasticsearch;
using Elastic.Esql.Extensions;
using Elastic.Transport;
using User = ElasticSearchDemo.User;

// 1. 创建客户端
var settings = new ElasticsearchClientSettings(new Uri("https://localhost:9200"))
                .Authentication(new BasicAuthentication("elastic", "es123456"))
                //.NET 不信任 Elasticsearch 的自签名证书, 忽略证书验证（开发阶段）
                .ServerCertificateValidationCallback((_, _, _, _) => true);
var client = new ElasticsearchClient(settings);

// 2. 创建索引
await client.Indices.CreateAsync("users");

// 3. 插入数据
var user = new User { Id = 1, Name = "Tom", Age = 18 };
var user1 = new User { Id = 2, Name = "Tom2", Age = 20 };
var response = await client.IndexAsync(user, i => i.Index("users").Id(user.Id));
await client.IndexAsync(user1, i => i.Index("users").Id(user1.Id));

// 4. 查询数据（ID查询）
var getResponse = await client.GetAsync<User>(1, g => g.Index("users"));
var getResponse2 = await client.GetAsync<User>(2, g => g.Index("users"));
Console.WriteLine($"查询ID=1: {getResponse.Source?.Name}");
Console.WriteLine($"查询ID=2: {getResponse2.Source?.Name}");

// 5. 更新数据
await client.UpdateAsync<User, User>("users", 1, u => u.Doc(new User
{
    Name = "Tom Updated",
    Age = 20
}));

// 6. 搜索（全文）
var searchResponse = await client.SearchAsync<User>(s => s
    .Indices("users")
    .From(0)
    .Size(10)
    .Query(q => q
        .Match(m => m //注意：因为 Name 是一个文本字段，默认会被分词，所以查询不到Tom2，因为Tom2会被分词为一个词，如果要接近模糊搜索，可以使用QueryStriung或者Wildcard，或者使用Esql
            .Field(f => f.Name)
            .Query("Tom")
        )
    )
);
Console.WriteLine("搜索结果：");
foreach (var doc in searchResponse.Documents)
{
    Console.WriteLine($"{doc.Name} - {doc.Age}");
}

// 7. 使用 ESQL 查询
//client.Esql.QueryAsync 返回类型是IAsyncEnumerable ，需要使用 await foreach 来遍历结果，或者使用 ToListAsync() 将结果转换为 List。
var esqlResponse = client.Esql.QueryAsync<User>(q =>
    q.From("users")
    .Where(p => p.Name.Contains("Tom"))
    .OrderByDescending(p => p.Age)
    .Take(10)
    );
Console.WriteLine("ESQL 搜索结果：");
await foreach (var item in esqlResponse)
{
    Console.WriteLine(item.Name);
}

// 8. 删除
await client.DeleteAsync("users", 1);
Console.WriteLine("完成！");

Console.ReadLine();